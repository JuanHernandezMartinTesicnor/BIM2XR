#include "pch.h"
#include "PCDRegistration.h"
#include "PCDRegistration.g.cpp"

#include "open3d/geometry/BoundingVolume.h"
#include "open3d/pipelines/registration/CorrespondenceChecker.h"
#include "open3d/pipelines/registration/Registration.h"

#include "Eigen/Eigenvalues"

constexpr size_t HIST_SAMPLES = 2000;
constexpr size_t HIST_BINS = 32;
constexpr float HIST_MAX_DIST = 50.0f;

namespace winrt::BIM2XRUnityPlugin::implementation
{
	void PCDRegistration::SetDownsamplingSizes(array_view<const UINT32> downsampleSizes)
	{
		m_NumDownsamples = downsampleSizes.size();
		m_DownsampleSizes.resize(m_NumDownsamples);
		memcpy(m_DownsampleSizes.data(), downsampleSizes.data(), m_NumDownsamples * sizeof(UINT32));

		// Order sizes from smallest to biggest (less precision to more precision)
		std::sort(m_DownsampleSizes.begin(), m_DownsampleSizes.end());
	}

	void PCDRegistration::SetTargetPCD(array_view<const double> vertices)
	{
		// We store the downsampled clouds and the original
		m_TargetPCD = MultiPCD(m_NumDownsamples + 1);
		m_TargetPCD[m_NumDownsamples] = PCD();

		uint32_t arraySize = vertices.size() / 3;

		m_TargetPCD[m_NumDownsamples].pcd.points_ = std::vector<Eigen::Vector3d>(arraySize);

		for (int i = 0; i < (int)arraySize; i++)
		{
			m_TargetPCD[m_NumDownsamples].pcd.points_[i][0] = vertices[3 * i + 0];
			m_TargetPCD[m_NumDownsamples].pcd.points_[i][1] = vertices[3 * i + 1];
			m_TargetPCD[m_NumDownsamples].pcd.points_[i][2] = vertices[3 * i + 2];
		}

		// Estimate point spacing
		ComputeSpacing(m_TargetPCD[m_NumDownsamples]);

		// Estimate normals and compute FPFH
		ComputeNormals(m_TargetPCD[m_NumDownsamples]);

		// Compute FPFH
		ComputeFPFH(m_TargetPCD[m_NumDownsamples]);

		// Compute structural descriptors
		ComputeDescriptor(m_TargetPCD[m_NumDownsamples], HIST_SAMPLES, HIST_BINS);

		// Do the downsample versions
		DownsamplePCD(m_TargetPCD);
	}

	void PCDRegistration::GetTargetPCD(array_view<double> vertices)
	{
		uint32_t arraySize = vertices.size() / 3;

		for (int i = 0; i < (int)arraySize; i++)
		{
			vertices[3 * i + 0] = m_TargetPCD[m_NumDownsamples].pcd.points_[i][0];
			vertices[3 * i + 1] = m_TargetPCD[m_NumDownsamples].pcd.points_[i][1];
			vertices[3 * i + 2] = m_TargetPCD[m_NumDownsamples].pcd.points_[i][2];
		}
	}

	void PCDRegistration::AddCandidatePCD(array_view<const double> vertices)
	{
		uint32_t arraySize = vertices.size() / 3;

		m_CandidatePcdList.push_back(MultiPCD(m_NumDownsamples + 1));

		m_CandidatePcdList.back()[m_NumDownsamples].pcd.points_ = std::vector<Eigen::Vector3d>(arraySize);

		for (int i = 0; i < (int)arraySize; i++)
		{
			m_CandidatePcdList.back()[m_NumDownsamples].pcd.points_[i][0] = vertices[3 * i + 0];
			m_CandidatePcdList.back()[m_NumDownsamples].pcd.points_[i][1] = vertices[3 * i + 1];
			m_CandidatePcdList.back()[m_NumDownsamples].pcd.points_[i][2] = vertices[3 * i + 2];
		}

		// Estimate point spacing
		ComputeSpacing(m_CandidatePcdList.back()[m_NumDownsamples]);

		// Estimate normals and compute FPFH
		ComputeNormals(m_CandidatePcdList.back()[m_NumDownsamples]);

		// Compute FPFH
		ComputeFPFH(m_CandidatePcdList.back()[m_NumDownsamples]);

		// Compute structural descriptors
		ComputeDescriptor(m_CandidatePcdList.back()[m_NumDownsamples], HIST_SAMPLES, HIST_BINS);

		DownsamplePCD(m_CandidatePcdList.back());
	}

	void PCDRegistration::RecalculateDownsample()
	{
		// Recalculate downsampled versions of all candidate PCDs
		for (auto& pcd : m_CandidatePcdList)
		{
			DownsamplePCD(pcd);
		}
	}

	com_array<float> PCDRegistration::GetCandidatePCD(int index)
	{
		std::vector<float> pcd(m_CandidatePcdList[index][m_NumDownsamples].pcd.points_.size() * 3);

		for (int i = 0; i < m_CandidatePcdList[index][m_NumDownsamples].pcd.points_.size(); i++)
		{
			pcd[i * 3 + 0] = (float)m_CandidatePcdList[index][m_NumDownsamples].pcd.points_[i][0];
			pcd[i * 3 + 1] = (float)m_CandidatePcdList[index][m_NumDownsamples].pcd.points_[i][1];
			pcd[i * 3 + 2] = (float)m_CandidatePcdList[index][m_NumDownsamples].pcd.points_[i][2];
		}

		return com_array<float>(std::move_iterator(pcd.begin()), std::move_iterator(pcd.end()));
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
		int maxIterations[] = { 10000, 50000, 100000 };
		std::vector<float> fitness(m_CandidatePcdList.size(), 0.0f);
		memset(execTimes.data(), 0, m_CandidatePcdList.size() * m_NumDownsamples * sizeof(UINT32));

		std::vector<size_t> candidateIndices = std::vector<size_t>();
		//std::vector<size_t> candidateIndices = std::vector<size_t>(m_CandidatePcdList.size());
		//std::iota(candidateIndices.begin(), candidateIndices.end(), 0);

		float minScore = 0.8f;
		for (int i = 0; i < m_CandidatePcdList.size(); i++)
		{
			fitness[i] = CompareDescriptors(m_TargetPCD[m_NumDownsamples], m_CandidatePcdList[i][m_NumDownsamples]);

			if (fitness[i] >= minScore) candidateIndices.push_back(static_cast<size_t>(i));
		}

		for (int gridIndex = 0; gridIndex < m_NumDownsamples; gridIndex++)
		{
			// Execute RANSAC for every candidate poincloud
#pragma omp parallel for
			for (int i = 0; i < (int)candidateIndices.size(); i++)
			{
				std::chrono::high_resolution_clock::time_point start, end;
				start = std::chrono::high_resolution_clock::now();
				size_t candidateIndex = candidateIndices[i];

				// To compute the distace checker we need a distance threshold. We can use the average of the estimated spacing from both pcds.
				// threshold = ((spacing1 + spacing2) * 0.5) * k
				// k is a constant between 1.0 and 2.0. To improve performance a bit, we can multiply the 0.5 with k. Now its value goes from 0.5 to 1.0
				double distanceThreshold = (m_CandidatePcdList[candidateIndex][gridIndex].estimatedSpacing + m_TargetPCD[gridIndex].estimatedSpacing) * 0.75;
				open3d::pipelines::registration::CorrespondenceCheckerBasedOnEdgeLength edgeCheck(correspondenceEdgeLenght);
				open3d::pipelines::registration::CorrespondenceCheckerBasedOnDistance distanceCheck(distanceThreshold);
				//open3d::pipelines::registration::CorrespondenceCheckerBasedOnNormal normalCheck(0.5236);  // ~30º

				open3d::pipelines::registration::RANSACConvergenceCriteria convergenceCriteria = open3d::pipelines::registration::RANSACConvergenceCriteria();
				//convergenceCriteria.max_iteration_ = maxIterations[gridIndex];

				std::vector<std::reference_wrapper<const open3d::pipelines::registration::CorrespondenceChecker>> checkers = { distanceCheck, edgeCheck };

				open3d::pipelines::registration::RegistrationResult res = open3d::pipelines::registration::RegistrationRANSACBasedOnFeatureMatching(
					m_CandidatePcdList[candidateIndex][gridIndex].pcd, m_TargetPCD[gridIndex].pcd,
					*m_CandidatePcdList[candidateIndex][gridIndex].fpfh, *m_TargetPCD[gridIndex].fpfh, true, distanceThreshold,
					open3d::pipelines::registration::TransformationEstimationPointToPoint(false), 3,
					checkers,
					convergenceCriteria);

				// Store fitness result
				/*
				if (res.fitness_ < 0.15 || res.inlier_rmse_ > 0.1)  // If fitness is too low or RMSE too high, result can't be good
					fitness[candidateIndex] = 0.0f;
				else
					fitness[candidateIndex] = res.fitness_ / res.inlier_rmse_;
				*/
				fitness[candidateIndex] = res.fitness_ / res.inlier_rmse_;

				// Store resulting transform
				memcpy(&(transform.front()) + 16 * candidateIndex, &(res.transformation_), 16 * sizeof(double));

				end = std::chrono::high_resolution_clock::now();
				execTimes[candidateIndex + (size_t)gridIndex * m_CandidatePcdList.size()] = (UINT32)std::chrono::duration_cast<std::chrono::milliseconds>(end - start).count();
			}

			// Sort results
			sortIndices<float>(fitness, candidateIndices);

			// Try again on the best half
			size_t bestHalf = candidateIndices.size() >> 1;
			candidateIndices.resize(bestHalf > 0 ? bestHalf : 1);
		}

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

		open3d::pipelines::registration::RegistrationResult res = open3d::pipelines::registration::RegistrationRANSACBasedOnFeatureMatching(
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




	float PCDRegistration::ICP(array_view<double> transform, const array_view<const double> initTransform, int pcdID, double maxCorrespondenceDist, int maxIterations, array_view<UINT32> execTime)
	{
		Eigen::Matrix4d initT = Eigen::Matrix4d();

		// Copy initTransform vector to an Eigen matrix
		for (int i = 0; i < 4; i++)
			for (int j = 0; j < 4; j++)
				initT(j, i) = initTransform[i * 4 + j];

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

		return (float)(res.fitness_ / res.inlier_rmse_);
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

	// Use a regular grid (voxel grid) to downsample the pcd
	// Aproximate the grid size using the pcd volume and the target points (maxPoints)
	// The results will be a downsampled pcd with its number of points close to maxPoints
	/*
	std::vector<Eigen::Vector3d> PCDRegistration::ReducePoints(PCD& pcd, uint32_t maxPoints)
	{
		std::unordered_set<size_t> regularGrid;
		std::vector<Eigen::Vector3d>& points = pcd.pcd.points_;
		std::vector<Eigen::Vector3d> selectedPoints;
		selectedPoints.reserve(points.size());

		Eigen::Vector3d pcdExtent = pcd.pcd.GetAxisAlignedBoundingBox().GetExtent();
		double gridSize = std::cbrt((pcdExtent[0] * pcdExtent[1] * pcdExtent[2]) / static_cast<double>(maxPoints));

		for (int j = 0; j < points.size(); j++)
		{
			size_t hash = HashPoint(points[j], gridSize);

			if (regularGrid.find(hash) == regularGrid.end())
			{
				selectedPoints.push_back(points[j]);
				regularGrid.insert(hash);
			}
		}

		return selectedPoints;
	}
	*/

	// Farthest (or furthest) point sampling
	PCD PCDRegistration::ReducePoints(const PCD& pcd, uint32_t maxPoints)
	{
		const std::vector<Eigen::Vector3d>& points = pcd.pcd.points_;
		const std::vector<Eigen::Vector3d>& normals = pcd.pcd.normals_;
		const size_t cloudPoints = points.size();
		std::vector<double> minDistances(cloudPoints, std::numeric_limits<double>::max());

		if (pcd.pcd.points_.size() < maxPoints)
			return pcd;

		PCD newPCD = PCD();
		newPCD.pcd.points_.reserve(maxPoints);
		newPCD.pcd.normals_.reserve(maxPoints);
		newPCD.fpfh->Resize(pcd.fpfh->Dimension(), maxPoints);

		std::mt19937 rng(42);
		std::uniform_int_distribution<size_t> dist(0, cloudPoints - 1);
		size_t firstIndex = dist(rng);

		newPCD.pcd.points_.push_back(points[firstIndex]);
		newPCD.pcd.normals_.push_back(normals[firstIndex]);
		newPCD.fpfh->data_.col(0) = pcd.fpfh->data_.col(firstIndex);
		minDistances[firstIndex] = 0.0;

		for (size_t i = 1; i < maxPoints; ++i) {
			const auto& refPoint = newPCD.pcd.points_.back();

			// Actualizar minDistances en paralelo
#pragma omp parallel for schedule(static)
			for (int j = 0; j < static_cast<int>(cloudPoints); ++j) {
				if (minDistances[j] > 0.0) {
					double dist2 = (points[j] - refPoint).squaredNorm();
					if (dist2 < minDistances[j]) {
						minDistances[j] = dist2;
					}
				}
			}

			// Reducción paralela para encontrar el índice del punto más lejano
			size_t bestIdx = 0;
			double bestDist = -1.0;

#pragma omp parallel
			{
				size_t localBestIdx = 0;
				double localBestDist = -1.0;

#pragma omp for nowait
				for (int j = 0; j < static_cast<int>(cloudPoints); ++j) {
					if (minDistances[j] > localBestDist) {
						localBestDist = minDistances[j];
						localBestIdx = j;
					}
				}

#pragma omp critical
				{
					if (localBestDist > bestDist) {
						bestDist = localBestDist;
						bestIdx = localBestIdx;
					}
				}
			}

			newPCD.pcd.points_.push_back(points[bestIdx]);
			newPCD.pcd.normals_.push_back(normals[bestIdx]);
			newPCD.fpfh->data_.col(i) = pcd.fpfh->data_.col(bestIdx);
			minDistances[bestIdx] = 0.0;
		}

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
		std::vector<Eigen::Vector3d>& points = pcds[m_NumDownsamples].pcd.points_;

		//#pragma omp parallel for
		for (int i = 0; i < m_NumDownsamples; i++)
		{
			pcds[i] = ReducePoints(pcds[m_NumDownsamples], m_DownsampleSizes[i]);

			// Estimate point spacing
			ComputeSpacing(pcds[i]);

			// Estimate normals
			ComputeNormals(pcds[i]);

			// Compute FPFH
			ComputeFPFH(pcds[i]);

			// Copy structural descriptor from the original point cloud
			pcds[i].desc = pcds[m_NumDownsamples].desc;
		}
	}

	/**
	  *   \brief Compute point spacing aproximation
	  *
	  *   \param PCD& pcd: Point cloud reference.
	  *
	  **/
	void PCDRegistration::ComputeSpacing(PCD& pcd)
	{
		double pcdDiagonal = (pcd.pcd.GetMaxBound() - pcd.pcd.GetMinBound()).norm();
		pcd.estimatedSpacing = pcdDiagonal / std::cbrt(static_cast<double>(pcd.pcd.points_.size()));    // std::cbrt is the cube root
	}

	/**
	  *   \brief Compute normals aproximation for a given point cloud
	  *
	  *   \param PCD& pcd: Point cloud reference.
	  *
	  **/
	void PCDRegistration::ComputeNormals(PCD& pcd)
	{
		double radiusNormal = pcd.estimatedSpacing * 2.0;
		pcd.pcd.EstimateNormals(open3d::geometry::KDTreeSearchParamHybrid(radiusNormal, 30));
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
