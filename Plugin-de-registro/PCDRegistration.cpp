#include "pch.h"
#include "PCDRegistration.h"
#include "PCDRegistration.g.cpp"

#include "open3d/geometry/BoundingVolume.h"
#include "open3d/pipelines/registration/CorrespondenceChecker.h"
#include "open3d/pipelines/registration/Registration.h"
#include "open3d/geometry/KDTreeFlann.h"

#include "Eigen/Eigenvalues"

#include "log.h"
#include "CustomRANSAC.h"

constexpr size_t HIST_SAMPLES = 2000;
constexpr size_t HIST_BINS = 32;
constexpr float HIST_MAX_DIST = 50.0f;

namespace winrt::BIM2XRUnityPlugin::implementation
{
	void PCDRegistration::SetBaseSize(double sampleSize)
	{
		std::wstringstream ss;
		ss << L"Set base size: " << sampleSize;
		LogToFile(ss.str());
		m_BaseSize = sampleSize;
	}

	void PCDRegistration::SetDownsamplingSizes(array_view<const double> downsampleSizes)
	{
		std::wstringstream ss;
		ss << L"Set downsample sizes.";
		LogToFile(ss.str());
		m_NumDownsamples = downsampleSizes.size();
		m_DownsampleSizes.resize(m_NumDownsamples);
		memcpy(m_DownsampleSizes.data(), downsampleSizes.data(), m_NumDownsamples * sizeof(double));

		// Order sizes from biggest to smallest (less precision to more precision)
		std::sort(m_DownsampleSizes.begin(), m_DownsampleSizes.end(), std::greater<double>());
	}

	void PCDRegistration::SetTargetPCD(array_view<const double> vertices, array_view<const double> normals)
	{
		LogToFile(L"Start add target.");

		// We store the downsampled clouds and the original
		m_TargetPCD = MultiPCD(m_NumDownsamples + 1);
		m_TargetPCD[m_NumDownsamples] = PCD();

		uint32_t arraySize = vertices.size() / 3;

		m_TargetPCD[m_NumDownsamples].pcd.points_ = std::vector<Eigen::Vector3d>(arraySize);
		std::vector<Eigen::Vector3d> camNormals(arraySize);

		for (int i = 0; i < (int)arraySize; i++)
		{
			m_TargetPCD[m_NumDownsamples].pcd.points_[i][0] = vertices[3 * i + 0];
			m_TargetPCD[m_NumDownsamples].pcd.points_[i][1] = vertices[3 * i + 1];
			m_TargetPCD[m_NumDownsamples].pcd.points_[i][2] = vertices[3 * i + 2];

			camNormals[i][0] = normals[3 * i + 0];
			camNormals[i][1] = normals[3 * i + 1];
			camNormals[i][2] = normals[3 * i + 2];
		}

		// Set point spacing
		m_TargetPCD[m_NumDownsamples].estimatedSpacing = m_BaseSize;
			
		// Estimate normals and compute FPFH
		ComputeNormals(m_TargetPCD[m_NumDownsamples]);

		// Orient computed normals with camera normals from Unity
		#pragma omp parallel for
		for (int i = 0; i < static_cast<int>(arraySize); i++)
		{
			double dotProd = camNormals[i].dot(m_TargetPCD[m_NumDownsamples].pcd.normals_[i]);

			if (dotProd < 0.0)	m_TargetPCD[m_NumDownsamples].pcd.normals_[i] *= -1.0;
		}

		// Compute FPFH
		ComputeFPFH(m_TargetPCD[m_NumDownsamples]);

		// Compute structural descriptors
		ComputeDescriptor(m_TargetPCD[m_NumDownsamples], HIST_SAMPLES, HIST_BINS);

		// Extract edges from target 
		//ExtractEdges(m_TargetPCD[m_NumDownsamples]);

		// Do the downsample versions
		DownsamplePCD(m_TargetPCD);

		LogToFile(L"Target Added");
	}

	void PCDRegistration::GetTargetPCD(com_array<float>& vertices, com_array<float>& normals)
	{
		vertices = com_array<float>(m_TargetPCD[m_NumDownsamples].pcd.points_.size() * 3);
		normals = com_array<float>(m_TargetPCD[m_NumDownsamples].pcd.points_.size() * 3);

		for (int i = 0; i < (int)m_TargetPCD[m_NumDownsamples].pcd.points_.size(); i++)
		{
			vertices[3 * i + 0] = static_cast<float>(m_TargetPCD[m_NumDownsamples].pcd.points_[i][0]);
			vertices[3 * i + 1] = static_cast<float>(m_TargetPCD[m_NumDownsamples].pcd.points_[i][1]);
			vertices[3 * i + 2] = static_cast<float>(m_TargetPCD[m_NumDownsamples].pcd.points_[i][2]);

			normals[3 * i + 0] = static_cast<float>(m_TargetPCD[m_NumDownsamples].pcd.normals_[i][0]);
			normals[3 * i + 1] = static_cast<float>(m_TargetPCD[m_NumDownsamples].pcd.normals_[i][1]);
			normals[3 * i + 2] = static_cast<float>(m_TargetPCD[m_NumDownsamples].pcd.normals_[i][2]);
		}
	}

	UINT32 PCDRegistration::GetTargetSize()
	{
		return static_cast<UINT32>(m_TargetPCD[m_NumDownsamples].pcd.points_.size());
	}

	void PCDRegistration::AddCandidatePCD(array_view<const double> vertices, array_view<const double> normals)
	{
		std::wstringstream ss;
		LogToFile(L"Start add candidate.");
		uint32_t arraySize = vertices.size() / 3;

		m_CandidatePcdList.push_back(MultiPCD(m_NumDownsamples + 1));

		m_CandidatePcdList.back()[m_NumDownsamples].pcd.points_ = std::vector<Eigen::Vector3d>(arraySize);
		m_CandidatePcdList.back()[m_NumDownsamples].pcd.normals_ = std::vector<Eigen::Vector3d>(arraySize);

		for (int i = 0; i < (int)arraySize; i++)
		{
			m_CandidatePcdList.back()[m_NumDownsamples].pcd.points_[i][0] = vertices[3 * i + 0];
			m_CandidatePcdList.back()[m_NumDownsamples].pcd.points_[i][1] = vertices[3 * i + 1];
			m_CandidatePcdList.back()[m_NumDownsamples].pcd.points_[i][2] = vertices[3 * i + 2];

			m_CandidatePcdList.back()[m_NumDownsamples].pcd.normals_[i][0] = normals[3 * i + 0];
			m_CandidatePcdList.back()[m_NumDownsamples].pcd.normals_[i][1] = normals[3 * i + 1];
			m_CandidatePcdList.back()[m_NumDownsamples].pcd.normals_[i][2] = normals[3 * i + 2];
		}

		// Estimate point spacing
		LogToFile(L"\tEstimate point spacing.");
		m_CandidatePcdList.back()[m_NumDownsamples].estimatedSpacing = m_BaseSize;

		// Estimate normals
		//LogToFile(L"\tEstimate normals.");
		//ComputeNormals(m_CandidatePcdList.back()[m_NumDownsamples]);

		// Compute FPFH
		LogToFile(L"\tCompute FPFH.");
		ComputeFPFH(m_CandidatePcdList.back()[m_NumDownsamples]);

		// Compute structural descriptors
		LogToFile(L"\tCompute structural descriptors.");
		ComputeDescriptor(m_CandidatePcdList.back()[m_NumDownsamples], HIST_SAMPLES, HIST_BINS);

		// Extract edges
		//LogToFile(L"\tExtract edges.");
		//ExtractEdges(m_CandidatePcdList.back()[m_NumDownsamples]);

		// Create downsampled versions
		LogToFile(L"\tCreate downsampled versions.");
		DownsamplePCD(m_CandidatePcdList.back());

		LogToFile(L"Candidate added");
	}

	void PCDRegistration::RecalculateDownsample()
	{
		// Recalculate downsampled versions of all candidate PCDs
		for (auto& pcd : m_CandidatePcdList)
		{
			DownsamplePCD(pcd);
		}
	}

	void PCDRegistration::GetCandidatePCD(int index, com_array<float>& vertices, com_array<float>& normals)
	{
		vertices = com_array<float>(m_CandidatePcdList[index][m_NumDownsamples].pcd.points_.size() * 3);
		normals = com_array<float>(m_CandidatePcdList[index][m_NumDownsamples].pcd.points_.size() * 3);

		for (int i = 0; i < (int)m_CandidatePcdList[index][m_NumDownsamples].pcd.points_.size(); i++)
		{
			vertices[3 * i + 0] = static_cast<float>(m_CandidatePcdList[index][m_NumDownsamples].pcd.points_[i][0]);
			vertices[3 * i + 1] = static_cast<float>(m_CandidatePcdList[index][m_NumDownsamples].pcd.points_[i][1]);
			vertices[3 * i + 2] = static_cast<float>(m_CandidatePcdList[index][m_NumDownsamples].pcd.points_[i][2]);

			normals[3 * i + 0] = static_cast<float>(m_CandidatePcdList[index][m_NumDownsamples].pcd.normals_[i][0]);
			normals[3 * i + 1] = static_cast<float>(m_CandidatePcdList[index][m_NumDownsamples].pcd.normals_[i][1]);
			normals[3 * i + 2] = static_cast<float>(m_CandidatePcdList[index][m_NumDownsamples].pcd.normals_[i][2]);
		}
	}

	UINT32 PCDRegistration::GetCandidateSize(int index)
	{
		return static_cast<UINT32>(m_CandidatePcdList[index][m_NumDownsamples].pcd.points_.size());
	}

	// https://stackoverflow.com/questions/1577475/c-sorting-and-keeping-track-of-indexes
	template <typename T>
	void sortIndices(const std::vector<T>& v, std::vector<size_t>& indices)
	{
		std::vector<size_t> aux = indices;

		// sort indexes based on comparing values in v
		// using std::stable_sort instead of std::sort
		// to avoid unnecessary index re-orderings
		// when v contains elements of equal values 
		std::stable_sort(aux.begin(), aux.end(),
			[&v](size_t i1, size_t i2) {return v[i1] > v[i2]; });

		indices = aux;
	}

	com_array<float> PCDRegistration::RANSAC(array_view<double> transform, double correspondenceEdgeLenght, array_view<UINT32> execTimes)
	{
		LogToFile(L"RANSAC");

		std::vector<float> fitness(m_CandidatePcdList.size(), 0.0f);
		memset(execTimes.data(), 0, m_CandidatePcdList.size() * m_NumDownsamples * sizeof(UINT32));

		const size_t targetSize = m_TargetPCD[m_NumDownsamples].pcd.points_.size();
		const size_t minSize = targetSize * 0.4f;
		const size_t maxSize = targetSize * 1.5f;

		std::vector<size_t> candidateIndices = std::vector<size_t>();
		//std::vector<size_t> candidateIndices = std::vector<size_t>(m_CandidatePcdList.size());
		//std::iota(candidateIndices.begin(), candidateIndices.end(), 0);
		/*
		float minScore = 0.0f;
		for (int i = 0; i < m_CandidatePcdList.size(); i++)
		{
			fitness[i] = CompareDescriptors(m_TargetPCD[m_NumDownsamples], m_CandidatePcdList[i][m_NumDownsamples]);

			if (fitness[i] >= minScore) candidateIndices.push_back(static_cast<size_t>(i));
		}
		*/
		LogToFile(L"\tCompare Descriptors Done");

		for (int i = 0; i < m_CandidatePcdList.size(); i++)
		{
			const size_t candidateSize = m_CandidatePcdList[i][m_NumDownsamples].pcd.points_.size();

			if (candidateSize >= minSize && candidateSize <= maxSize) 
				candidateIndices.push_back(static_cast<size_t>(i));
		}

		for (int gridIndex = 0; gridIndex < m_NumDownsamples; gridIndex++)
		{
			// Execute RANSAC for every candidate poincloud
			#pragma omp parallel for
			for (int i = 0; i < (int)candidateIndices.size(); i++)
			{
				std::wstringstream ss;

				std::chrono::high_resolution_clock::time_point start, end;
				start = std::chrono::high_resolution_clock::now();
				size_t candidateIndex = candidateIndices[i];

				// To compute the distace checker we need a distance threshold. We can use the max of the estimated spacing from both pcds.
				double distanceThreshold = std::max(m_CandidatePcdList[candidateIndex][gridIndex].estimatedSpacing, m_TargetPCD[gridIndex].estimatedSpacing) * 1.5;
				open3d::pipelines::registration::CorrespondenceCheckerBasedOnEdgeLength edgeCheck(correspondenceEdgeLenght);
				open3d::pipelines::registration::CorrespondenceCheckerBasedOnDistance distanceCheck(distanceThreshold);
				open3d::pipelines::registration::CorrespondenceCheckerBasedOnNormal normalCheck(0.5236);  // ~30º

				ss << "\tDistance Threshold: " << distanceThreshold;
				LogToFile(ss.str());
				ss.clear();

				open3d::pipelines::registration::RANSACConvergenceCriteria convergenceCriteria = open3d::pipelines::registration::RANSACConvergenceCriteria();
				//convergenceCriteria.max_iteration_ = maxIterations[gridIndex];

				std::vector<std::reference_wrapper<const open3d::pipelines::registration::CorrespondenceChecker>> checkers = { distanceCheck, edgeCheck, normalCheck };

				open3d::pipelines::registration::RegistrationResult res = open3d::pipelines::registration::RegistrationRANSACBasedOnFeatureMatching(
					m_CandidatePcdList[candidateIndex][gridIndex].pcd, m_TargetPCD[gridIndex].pcd,
					*m_CandidatePcdList[candidateIndex][gridIndex].fpfh, *m_TargetPCD[gridIndex].fpfh, true, distanceThreshold,
					open3d::pipelines::registration::TransformationEstimationPointToPoint(false), 3,
					checkers,
					convergenceCriteria);

				LogToFile(L"\tRun RANSAC");

				// Store fitness result
				//fitness[candidateIndex] = res.fitness_ / res.inlier_rmse_;
				//fitness[candidateIndex] = res.fitness_;
				const double maxCorrespondenceDist = std::max(m_CandidatePcdList[candidateIndex][m_NumDownsamples].estimatedSpacing, m_TargetPCD[m_NumDownsamples].estimatedSpacing) * 1.2;
				auto evalRes = open3d::pipelines::registration::EvaluateRegistration(
					m_CandidatePcdList[candidateIndex][m_NumDownsamples].pcd, m_TargetPCD[m_NumDownsamples].pcd,
					maxCorrespondenceDist, res.transformation_
				);

				Eigen::Vector3d pcd1Center = Eigen::Vector3d::Zero();
				Eigen::Vector3d pcd2Center = Eigen::Vector3d::Zero();
				open3d::geometry::PointCloud candidateT(m_CandidatePcdList[candidateIndex][m_NumDownsamples].pcd);
				candidateT.Transform(res.transformation_);

				for (int i = 0; i < static_cast<int>(candidateT.points_.size()); i++)
				{
					pcd1Center += candidateT.points_[i];
				}
				pcd1Center /= static_cast<double>(candidateT.points_.size());

				for (int i = 0; i < static_cast<int>(m_TargetPCD[m_NumDownsamples].pcd.points_.size()); i++)
				{
					pcd2Center += m_TargetPCD[m_NumDownsamples].pcd.points_[i];
				}
				pcd2Center /= static_cast<double>(m_TargetPCD[m_NumDownsamples].pcd.points_.size());

				double distance = (pcd1Center - pcd2Center).norm();

				if (evalRes.correspondence_set_.empty())
					fitness[candidateIndex] = 0.0f;
				else
					fitness[candidateIndex] = static_cast<float>(evalRes.fitness_ / (evalRes.inlier_rmse_ + distance));

				// Invert back the registration result
				//Eigen::Matrix4d_u trans = res.transformation_.inverse();
				
				// Store resulting transform
				memcpy(&(transform.front()) + 16 * candidateIndex, &(res.transformation_), 16 * sizeof(double));

				end = std::chrono::high_resolution_clock::now();
				execTimes[candidateIndex + (size_t)gridIndex * m_CandidatePcdList.size()] = (UINT32)std::chrono::duration_cast<std::chrono::milliseconds>(end - start).count();

				ss << L"\tRegistration cloud: " << candidateIndex;
				LogToFile(ss.str());
			}

			// Sort results
			sortIndices<float>(fitness, candidateIndices);
			LogToFile(L"Sort results");

			// Try again on the best half
			size_t bestHalf = candidateIndices.size() >> 1;
			candidateIndices.resize(bestHalf > 0 ? bestHalf : 1);
			LogToFile(L"Resize candidates");
		}

		LogToFile(L"End RANSAC");
		return com_array<float>(std::move_iterator(fitness.begin()), std::move_iterator(fitness.end()));
	}


	com_array<float> PCDRegistration::LocalRANSAC(array_view<double> transform, double correspondenceEdgeLenght, array_view<UINT32> execTimes, int roomIndex)
	{
		std::vector<float> fitness(m_CandidatePcdList.size(), 0.0f);
		memset(execTimes.data(), 0, m_CandidatePcdList.size() * m_NumDownsamples - 1 * sizeof(UINT32));
		
		// Execute RANSAC for selected candidate poincloud
		std::chrono::high_resolution_clock::time_point start, end;
		start = std::chrono::high_resolution_clock::now();

		// To compute the distace checker we need a distance threshold. We can use the average of the estimated spacing from both pcds.
		// threshold = ((spacing1 + spacing2) * 0.5) * k
		// k is a constant between 1.0 and 2.0. To improve performance a bit, we can multiply the 0.5 with k. Now its value goes from 0.5 to 1.0
		double distanceThreshold = (m_CandidatePcdList[roomIndex][m_NumDownsamples - 1].estimatedSpacing + m_TargetPCD[m_NumDownsamples - 1].estimatedSpacing) * 0.75;
		open3d::pipelines::registration::CorrespondenceCheckerBasedOnEdgeLength edgeCheck = open3d::pipelines::registration::CorrespondenceCheckerBasedOnEdgeLength(correspondenceEdgeLenght);
		open3d::pipelines::registration::CorrespondenceCheckerBasedOnDistance distanceCheck = open3d::pipelines::registration::CorrespondenceCheckerBasedOnDistance(distanceThreshold);

		open3d::pipelines::registration::RANSACConvergenceCriteria convergenceCriteria = open3d::pipelines::registration::RANSACConvergenceCriteria();

		std::vector<std::reference_wrapper<const open3d::pipelines::registration::CorrespondenceChecker>> checkers = { distanceCheck, edgeCheck };
		/*
		open3d::pipelines::registration::RegistrationResult res = open3d::pipelines::registration::RegistrationRANSACBasedOnFeatureMatching(
			m_CandidatePcdList[roomIndex][m_NumDownsamples - 1].pcd, m_TargetPCD[m_NumDownsamples - 1].pcd,
			*m_CandidatePcdList[roomIndex][m_NumDownsamples - 1].fpfh, *m_TargetPCD[m_NumDownsamples - 1].fpfh, true, distanceThreshold,
			open3d::pipelines::registration::TransformationEstimationPointToPoint(false), 3,
			checkers,
			convergenceCriteria);
		*/
		open3d::pipelines::registration::RegistrationResult res = open3d::pipelines::registration::RegistrationRANSACBasedOnFeatureMatchingYLock(
			m_CandidatePcdList[roomIndex][m_NumDownsamples - 1].pcd, m_TargetPCD[m_NumDownsamples - 1].pcd,
			*m_CandidatePcdList[roomIndex][m_NumDownsamples - 1].fpfh, *m_TargetPCD[m_NumDownsamples - 1].fpfh, true, distanceThreshold,
			open3d::pipelines::registration::TransformationEstimationPointToPoint(false), 3,
			checkers,
			convergenceCriteria);

		// Store fitness result
		fitness[roomIndex] = res.fitness_ / res.inlier_rmse_;

		// Store resulting transform
		memcpy(&(transform.front()) + 16 * roomIndex, &(res.transformation_), 16 * sizeof(double));

		end = std::chrono::high_resolution_clock::now();
		execTimes[roomIndex + (size_t)(m_NumDownsamples - 1) * m_CandidatePcdList.size()] = (UINT32)std::chrono::duration_cast<std::chrono::milliseconds>(end - start).count();

		return com_array<float>(std::move_iterator(fitness.begin()), std::move_iterator(fitness.end()));
	}

	float PCDRegistration::ICP_Point(array_view<double> transform, const array_view<const double> initTransform, int pcdID, double maxCorrespondenceDist, int maxIterations, array_view<UINT32> execTime)
	{
		LogToFile(L"ICP Point to Point");

		Eigen::Matrix4d initT = Eigen::Matrix4d();

		// Copy initTransform vector to an Eigen matrix
		for (int i = 0; i < 4; i++)
			for (int j = 0; j < 4; j++)
				initT(j, i) = initTransform[i * 4 + j];

		LogToFile(L"\tCopy transform");

		std::chrono::high_resolution_clock::time_point start, end;
		start = std::chrono::high_resolution_clock::now();
		
		open3d::pipelines::registration::RegistrationResult res = open3d::pipelines::registration::RegistrationICP(
			m_CandidatePcdList[pcdID][m_NumDownsamples].pcd, m_TargetPCD[m_NumDownsamples].pcd, maxCorrespondenceDist, initT,
			open3d::pipelines::registration::TransformationEstimationPointToPoint(false),
			open3d::pipelines::registration::ICPConvergenceCriteria(1.0E-6, 1.0E-6, maxIterations)
		);

		memcpy(&(transform.front()), &(res.transformation_), 16 * sizeof(double));

		end = std::chrono::high_resolution_clock::now();
		execTime[0] = (UINT32)std::chrono::duration_cast<std::chrono::milliseconds>(end - start).count();

		LogToFile(L"End ICP");

		//return (float)(res.fitness_ / res.inlier_rmse_);
		return (float)res.fitness_;
	}

	float PCDRegistration::ICP_Plane(array_view<double> transform, const array_view<const double> initTransform, int pcdID, double maxCorrespondenceDist, int maxIterations, array_view<UINT32> execTime)
	{
		LogToFile(L"ICP Point to Plane");

		Eigen::Matrix4d initT = Eigen::Matrix4d();

		// Copy initTransform vector to an Eigen matrix
		for (int i = 0; i < 4; i++)
			for (int j = 0; j < 4; j++)
				initT(j, i) = initTransform[i * 4 + j];

		LogToFile(L"\tCopy transform");

		std::chrono::high_resolution_clock::time_point start, end;
		start = std::chrono::high_resolution_clock::now();

		const double voxelSize = std::max(m_CandidatePcdList[pcdID][m_NumDownsamples].estimatedSpacing, m_TargetPCD[m_NumDownsamples].estimatedSpacing);
		auto loss = std::make_shared<open3d::pipelines::registration::TukeyLoss>(1.5 * voxelSize);  // kernel size

		open3d::pipelines::registration::RegistrationResult res = open3d::pipelines::registration::RegistrationICP(
			m_CandidatePcdList[pcdID][m_NumDownsamples].pcd, m_TargetPCD[m_NumDownsamples].pcd, maxCorrespondenceDist, initT,
			open3d::pipelines::registration::TransformationEstimationPointToPlane(loss),
			open3d::pipelines::registration::ICPConvergenceCriteria(1.0E-6, 1.0E-6, maxIterations)
		);

		memcpy(&(transform.front()), &(res.transformation_), 16 * sizeof(double));

		end = std::chrono::high_resolution_clock::now();
		execTime[0] = (UINT32)std::chrono::duration_cast<std::chrono::milliseconds>(end - start).count();

		LogToFile(L"End ICP");

		//return (float)(res.fitness_ / res.inlier_rmse_);
		return (float)res.fitness_;
	}

	size_t HashPoint(const Eigen::Vector3d& vec, const double& precision)
	{
		double x = std::round(vec[0] / precision) * precision;
		double y = std::round(vec[1] / precision) * precision;
		double z = std::round(vec[2] / precision) * precision;

		// Combine vector components
		return std::hash<double>()(x) ^
			(std::hash<double>()(y) << 1) ^
			(std::hash<double>()(z) << 2);
	}

	void PCDRegistration::ExtractEdges(PCD& pcd)
	{
		LogToFile(L"Extracting edges...");

		const std::vector<Eigen::Vector3d>& points = pcd.pcd.points_;
		std::vector<double> curvature(points.size());

		Eigen::MatrixXd mat(3, points.size());
		for (size_t i = 0; i < points.size(); ++i) 
		{
			mat.col(i) = points[i];
		}

		LogToFile(L"\tPoints copied to matrix");

		open3d::geometry::KDTreeFlann kdtree(mat);

		for (size_t i = 0; i < curvature.size(); ++i)
		{
			std::vector<int> indices;
			std::vector<double> distances;
			Eigen::Vector3d queryPoint = points[i];
			kdtree.SearchRadius(queryPoint, 6.0 * pcd.estimatedSpacing, indices, distances);

			Eigen::MatrixXd neighbors(3, indices.size());
			for (size_t j = 0; j < indices.size(); ++j) 
			{
				neighbors.col(j) = mat.col(indices[j]);
			}

			Eigen::Vector3d mean = neighbors.rowwise().mean();
			Eigen::MatrixXd centered = neighbors.colwise() - mean;
			Eigen::Matrix3d cov = centered * centered.transpose();

			Eigen::SelfAdjointEigenSolver<Eigen::Matrix3d> solver(cov);
			Eigen::Vector3d evals = solver.eigenvalues();

			// Smallest eigen value / sum of eigen values
			curvature[i] = evals(0) / evals.sum();
		}

		LogToFile(L"\tCurvature computed");

		std::vector<size_t> selectedPoints;
		for (size_t i = 0; i < points.size(); ++i) 
		{
			if (curvature[i] > 0.075)
			{
				selectedPoints.push_back(i);
			}
		}

		LogToFile(L"\tGet points");

		PCD newPCD = PCD();
		newPCD.pcd.points_.resize(selectedPoints.size());
		newPCD.pcd.normals_.resize(selectedPoints.size());
		newPCD.fpfh->Resize(pcd.fpfh->Dimension(), selectedPoints.size());
		newPCD.estimatedSpacing = pcd.estimatedSpacing;

		LogToFile(L"\tPrepare new PCD");

		#pragma omp parallel for
		for (int i = 0; i < selectedPoints.size(); i++)
		{
			newPCD.pcd.points_[i] = points[selectedPoints[i]];
			newPCD.pcd.normals_[i] = pcd.pcd.normals_[selectedPoints[i]];
			newPCD.fpfh->data_.col(i) = pcd.fpfh->data_.col(selectedPoints[i]);
		}

		LogToFile(L"\tCopy points to new PCD");

		pcd = newPCD;

		LogToFile(L"\tAssign new PCD to actual PCD");
	}

	// Use a regular grid (voxel grid) to downsample the pcd
	// Aproximate the grid size using the pcd volume and the target points (maxPoints)
	// The results will be a downsampled pcd with its number of points close to maxPoints
	[[nodiscard]]
	PCD PCDRegistration::ReducePoints(const PCD& pcd, double precision)
	{
		std::unordered_set<size_t> regularGrid;
		const std::vector<Eigen::Vector3d>& points = pcd.pcd.points_;
		const std::vector<Eigen::Vector3d>& normals = pcd.pcd.normals_;

		std::vector<size_t> selectedIndices = std::vector<size_t>();

		for (size_t i = 0; i < points.size(); i++)
		{
			size_t hash = HashPoint(points[i], precision);

			if (regularGrid.find(hash) == regularGrid.end())
			{
				selectedIndices.push_back(i);
				regularGrid.insert(hash);
			}
		}

		PCD newPCD = PCD();
		newPCD.pcd.points_.resize(selectedIndices.size());
		newPCD.pcd.normals_.resize(selectedIndices.size());
		newPCD.fpfh->Resize(pcd.fpfh->Dimension(), selectedIndices.size());

		#pragma omp parallel for
		for (int i = 0; i < static_cast<int>(selectedIndices.size()); i++)
		{
			newPCD.pcd.points_[i] = points[selectedIndices[i]];
			newPCD.pcd.normals_[i] = normals[selectedIndices[i]];
			newPCD.fpfh->data_.col(i) = pcd.fpfh->data_.col(selectedIndices[i]);
		}

		newPCD.estimatedSpacing = precision;

		return newPCD;
	}

	/**
	  *   \brief Compute the downsampled versions of a point cloud
	  *
	  *   \param MultiPCD& pcds: Multi Point cloud reference. It must contain the original point cloud in pcds[m_NumDownsamples]
	  *
	  **/
	void PCDRegistration::DownsamplePCD(MultiPCD& pcds)
	{
		#pragma omp parallel for
		for (int i = 0; i < m_NumDownsamples; i++)
		{
			pcds[i] = ReducePoints(pcds[m_NumDownsamples], m_DownsampleSizes[i]);
			//pcds[i].pcd = *pcds[m_NumDownsamples].pcd.VoxelDownSample(m_DownsampleSizes[i]);
			//pcds[i].estimatedSpacing = m_DownsampleSizes[i];

			// Estimate normals
			//ComputeNormals(pcds[i]);

			// Compute FPFH
			//ComputeFPFH(pcds[i]);

			// Extract edges
			// Only extract edges for the smallest downsample size (more precision)
			if (i == (m_NumDownsamples - 1))
				ExtractEdges(pcds[i]);

			// Copy structural descriptor from the original point cloud
			pcds[i].desc = pcds[m_NumDownsamples].desc;
		}
	}

	/**
	  *   \brief Compute normals aproximation for a given point cloud
	  *
	  *   \param PCD& pcd: Point cloud reference.
	  *
	  **/
	void PCDRegistration::ComputeNormals(PCD& pcd)
	{
		const double radiusNormal = pcd.estimatedSpacing * 2.5;
		const int maxNN = 50;
		LogToFile(L"\t\tCompute normals.");
		pcd.pcd.EstimateNormals(open3d::geometry::KDTreeSearchParamHybrid(radiusNormal, maxNN));
		//LogToFile(L"\t\tOrient normals.");
		//pcd.pcd.OrientNormalsConsistentTangentPlane((size_t)maxNN);
	}

	/**
	  *   \brief Compute FPFH for a given point cloud
	  *
	  *   \param PCD& pcd: Point cloud reference.
	  *
	  **/
	void PCDRegistration::ComputeFPFH(PCD& pcd)
	{
		double radiusFeature = pcd.estimatedSpacing * 5.0;
		pcd.fpfh = open3d::pipelines::registration::ComputeFPFHFeature(pcd.pcd,
			open3d::geometry::KDTreeSearchParamHybrid(radiusFeature, 100));
	}

	/**
	  *   \brief Compute structural descriptor of a point cloud.
	  *
	  *   \param PCD& pcd: Point cloud reference.
	  *   \param size_t numSamples: Number of samples to use for inner distances histogram
	  *   \param size_t histBins: Number if bins in inner distances histogram
	  *
	  **/
	void PCDRegistration::ComputeDescriptor(PCD& pcd, size_t numSamples, size_t histBins)
	{
		// -- PCA-aligned Bounding Box --
		// Store cloud in a (N x 3) matrix
		Eigen::MatrixXd points(pcd.pcd.points_.size(), 3);
#pragma omp parallel for
		for (int i = 0; i < (int)pcd.pcd.points_.size(); i++)
		{
			points.row(i) = pcd.pcd.points_[i];
		}

		// Compute the mean point of the cloud
		Eigen::Vector3d meanPoint = points.colwise().mean();

		// Center the cloud matrix on the mean point
		points.rowwise() -= meanPoint.transpose();

		// Compute the covariance matrix of the cloud in the 3 dimensions (x, y, z)
		// The result is a (3 x 3) matrix
		Eigen::Matrix3d covariance = (points.transpose() * points) / points.rows();

		// Decompose the covariance matrix into Eigenvectors (axis of the cloud)
		// Solve the equation: cov * p = a * p
		// p    : Eigenvectors
		// a    : Eigenvalues
		Eigen::SelfAdjointEigenSolver<Eigen::Matrix3d> solver(covariance);
		Eigen::Matrix3d eigenVectors = solver.eigenvectors();

		// Transform points to the computed space
		Eigen::MatrixXd transPoints = points * eigenVectors;

		// Compute cloud aspect ratio and store it in structural descriptor
		Eigen::Vector3d minP = transPoints.colwise().minCoeff();
		Eigen::Vector3d maxP = transPoints.colwise().maxCoeff();
		Eigen::Vector3d extent = maxP - minP;
		pcd.desc.aspectRatio = extent / extent.maxCoeff();


		// -- Inner Distance Histogram --
		// Uniform distribution to select random points in cloud
		std::mt19937 rng(42);
		std::uniform_int_distribution<size_t> dist(0, pcd.pcd.points_.size() - 1);
		// Distance vector between random points pairs
		std::vector<float> distances;
		distances.reserve(numSamples);

		// Compute the distance between numSamples random pairs
		for (size_t i = 0; i < numSamples; ++i) {
			size_t i1 = dist(rng);
			size_t i2 = dist(rng);
			if (i1 == i2) continue;
			float d = static_cast<float>((pcd.pcd.points_[i1] - pcd.pcd.points_[i2]).norm());
			distances.push_back(d);
		}

		// Compute bin width
		float binWidth = HIST_MAX_DIST / histBins;
		pcd.desc.distanceHistogram.resize(histBins, 0.0f);

#pragma omp parallel for schedule(static)
		for (int i = 0; i < distances.size(); i++)
		{
			size_t bin = std::min(static_cast<size_t>(distances[i] / binWidth), histBins - 1);
			pcd.desc.distanceHistogram[bin] += 1.0f;
		}

		// Normalize histogram
		for (float& v : pcd.desc.distanceHistogram)
			v /= static_cast<float>(distances.size());
	}

	/**
	  *   \brief Compare two structural descriptors from tow point clouds
	  *
	  *   \param PCD& pcd1: Point cloud reference.
	  *   \param PCD& pcd2: Point cloud reference.
	  *
	  *   \return The diference between both descriptors in range [0, 1]
	  *
	  **/
	float PCDRegistration::CompareDescriptors(PCD& pcd1, PCD& pcd2)
	{
		StructuralDescriptor& A = pcd1.desc;
		StructuralDescriptor& B = pcd2.desc;

		float aspectDiff = (A.aspectRatio - B.aspectRatio).cwiseAbs().maxCoeff();
		float histDiff = 0.0f;

		// Both histograms must have the same number of bins
		for (size_t i = 0; i < A.distanceHistogram.size(); ++i)
			histDiff += std::abs(A.distanceHistogram[i] - B.distanceHistogram[i]);

		return 1.0f - ((aspectDiff + histDiff) * 0.3333333f);    // Normalize result [0.0f, 1.0f]
	}
}
