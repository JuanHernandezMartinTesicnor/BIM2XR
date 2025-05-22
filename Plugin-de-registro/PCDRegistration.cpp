#include "pch.h"
#include "PCDRegistration.h"
#include "PCDRegistration.g.cpp"

#include "open3d/geometry/BoundingVolume.h"
#include "open3d/pipelines/registration/CorrespondenceChecker.h"
#include "open3d/pipelines/registration/Registration.h"

#include "rply.h"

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

		// Estimate normals and compute FPFH
		ComputeFPFH(m_TargetPCD[m_NumDownsamples]);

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

		// Estimate normals and compute FPFH
		ComputeFPFH(m_CandidatePcdList.back()[m_NumDownsamples]);

		DownsamplePCD(m_CandidatePcdList.back());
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

		std::vector<size_t> candidateIndices(m_CandidatePcdList.size());
		std::iota(candidateIndices.begin(), candidateIndices.end(), 0);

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
				// threshold = (spacing1 * spacing2 * 0.5) * k
				// k is a constant between 1.0 and 2.0. To improve performance a bit, we can multiply the 0.5 with k. Now its value goes from 0.5 to 1.0
				double distanceThreshold = m_CandidatePcdList[candidateIndex][gridIndex].estimatedSpacing * m_TargetPCD[gridIndex].estimatedSpacing * 0.75;
				open3d::pipelines::registration::CorrespondenceCheckerBasedOnEdgeLength edgeCheck = open3d::pipelines::registration::CorrespondenceCheckerBasedOnEdgeLength(correspondenceEdgeLenght);
				open3d::pipelines::registration::CorrespondenceCheckerBasedOnDistance distanceCheck = open3d::pipelines::registration::CorrespondenceCheckerBasedOnDistance(distanceThreshold);

				open3d::pipelines::registration::RANSACConvergenceCriteria convergenceCriteria = open3d::pipelines::registration::RANSACConvergenceCriteria();
				convergenceCriteria.max_iteration_ = maxIterations[gridIndex];

				std::vector<std::reference_wrapper<const open3d::pipelines::registration::CorrespondenceChecker>> checkers = { distanceCheck, edgeCheck };

				open3d::pipelines::registration::RegistrationResult res = open3d::pipelines::registration::RegistrationRANSACBasedOnFeatureMatching(
					m_CandidatePcdList[candidateIndex][gridIndex].pcd, m_TargetPCD[gridIndex].pcd,
					m_CandidatePcdList[candidateIndex][gridIndex].fpfh, m_TargetPCD[gridIndex].fpfh, true, distanceThreshold,
					open3d::pipelines::registration::TransformationEstimationPointToPoint(false), 3,
					checkers,
					convergenceCriteria);

				// Store fitness result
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
		int maxIterations[] = { 10000, 50000, 100000 };
		std::vector<float> fitness(m_CandidatePcdList.size(), 0.0f);
		memset(execTimes.data(), 0, m_CandidatePcdList.size() * m_NumDownsamples * sizeof(UINT32));

		std::vector<size_t> candidateIndices(m_CandidatePcdList.size());
		std::iota(candidateIndices.begin(), candidateIndices.end(), 0);

		for (int gridIndex = 0; gridIndex < m_NumDownsamples; gridIndex++)
		{
			// Execute RANSAC for selected candidate poincloud
			std::chrono::high_resolution_clock::time_point start, end;
			start = std::chrono::high_resolution_clock::now();
			size_t candidateIndex = candidateIndices[roomIndex];

			// To compute the distace checker we need a distance threshold. We can use the average of the estimated spacing from both pcds.
			// threshold = (spacing1 * spacing2 * 0.5) * k
			// k is a constant between 1.0 and 2.0. To improve performance a bit, we can multiply the 0.5 with k. Now its value goes from 0.5 to 1.0
			double distanceThreshold = m_CandidatePcdList[candidateIndex][gridIndex].estimatedSpacing * m_TargetPCD[gridIndex].estimatedSpacing * 0.75;
			open3d::pipelines::registration::CorrespondenceCheckerBasedOnEdgeLength edgeCheck = open3d::pipelines::registration::CorrespondenceCheckerBasedOnEdgeLength(correspondenceEdgeLenght);
			open3d::pipelines::registration::CorrespondenceCheckerBasedOnDistance distanceCheck = open3d::pipelines::registration::CorrespondenceCheckerBasedOnDistance(distanceThreshold);

			open3d::pipelines::registration::RANSACConvergenceCriteria convergenceCriteria = open3d::pipelines::registration::RANSACConvergenceCriteria();
			convergenceCriteria.max_iteration_ = maxIterations[gridIndex];

			std::vector<std::reference_wrapper<const open3d::pipelines::registration::CorrespondenceChecker>> checkers = { distanceCheck, edgeCheck };

			open3d::pipelines::registration::RegistrationResult res = open3d::pipelines::registration::RegistrationRANSACBasedOnFeatureMatching(
				m_CandidatePcdList[candidateIndex][gridIndex].pcd, m_TargetPCD[gridIndex].pcd,
				m_CandidatePcdList[candidateIndex][gridIndex].fpfh, m_TargetPCD[gridIndex].fpfh, true, distanceThreshold,
				open3d::pipelines::registration::TransformationEstimationPointToPoint(false), 3,
				checkers,
				convergenceCriteria);

			// Store fitness result
			fitness[candidateIndex] = res.fitness_ / res.inlier_rmse_;

			// Store resulting transform
			memcpy(&(transform.front()) + 16 * candidateIndex, &(res.transformation_), 16 * sizeof(double));

			end = std::chrono::high_resolution_clock::now();
			execTimes[candidateIndex + (size_t)gridIndex * m_CandidatePcdList.size()] = (UINT32)std::chrono::duration_cast<std::chrono::milliseconds>(end - start).count();


			// Sort results
			sortIndices<float>(fitness, candidateIndices);

			// Try again on the best half
			size_t bestHalf = candidateIndices.size() >> 1;
			candidateIndices.resize(bestHalf > 0 ? bestHalf : 1);
		}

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
	std::vector<Eigen::Vector3d> PCDRegistration::ReducePoints(PCD& pcd, uint32_t maxPoints)
	{
		std::vector<Eigen::Vector3d>& points = pcd.pcd.points_;
		const size_t cloudPoints = points.size();
		std::vector<Eigen::Vector3d> selected;
		std::vector<double> minDistances(cloudPoints, std::numeric_limits<double>::max());

		std::mt19937 rng(42);
		std::uniform_int_distribution<size_t> dist(0, cloudPoints - 1);
		size_t firstIndex = dist(rng);

		selected.push_back(points[firstIndex]);
		minDistances[firstIndex] = 0.0;

		for (size_t i = 1; i < maxPoints; ++i) {
			const auto& refPoint = selected.back();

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

			selected.push_back(points[bestIdx]);
			minDistances[bestIdx] = 0.0;
		}

		return selected;
	}

	void PCDRegistration::DownsamplePCD(MultiPCD& pcds)
	{
		std::vector<Eigen::Vector3d>& points = pcds[m_NumDownsamples].pcd.points_;

		//#pragma omp parallel for
		for (int i = 0; i < m_NumDownsamples; i++)
		{
			pcds[i] = PCD();
			pcds[i].pcd.points_ = ReducePoints(pcds[m_NumDownsamples], m_DownsampleSizes[i]);

			ComputeFPFH(pcds[i]);
		}
	}

	void PCDRegistration::ComputeFPFH(PCD& pcd)
	{
		double pcdDiagonal = (pcd.pcd.GetMaxBound() - pcd.pcd.GetMinBound()).norm();
		pcd.estimatedSpacing = pcdDiagonal / std::cbrt(static_cast<double>(pcd.pcd.points_.size()));    // std::cbrt is the cube root

		double radiusNormal = pcd.estimatedSpacing * 2.0;
		pcd.pcd.EstimateNormals(open3d::geometry::KDTreeSearchParamHybrid(radiusNormal, 30));

		double radiusFeature = pcd.estimatedSpacing * 5.0;
		pcd.fpfh = *open3d::pipelines::registration::ComputeFPFHFeature(pcd.pcd,
			open3d::geometry::KDTreeSearchParamHybrid(radiusFeature, 100));
	}
}
