#include "Registration.h"

#include "open3d/geometry/KDTreeFlann.h"
#include "open3d/pipelines/registration/CorrespondenceChecker.h"
#include "open3d/pipelines/registration/Registration.h"
#include "Eigen/Eigenvalues"
#include "util.h"
#include "CustomRANSAC.h"

#include <unordered_set>
#include <numeric>

Registration::Registration(const std::vector<double> downsample_sizes, const bool extract_edges)
	:m_extract_edges(extract_edges)
{
	m_num_downsamples = downsample_sizes.size();
	m_downsample_sizes.resize(m_num_downsamples);
	memcpy(m_downsample_sizes.data(), downsample_sizes.data(), m_num_downsamples * sizeof(double));

	// Order sizes from biggest to smallest (less precision to more precision)
	std::sort(m_downsample_sizes.begin(), m_downsample_sizes.end(), std::greater<double>());
}

void Registration::SetTargetPcd(const std::shared_ptr<open3d::geometry::PointCloud> pcd, double voxel_size)
{
	std::cout << "Uploading target...\n";
	m_target = MultiPCD(m_num_downsamples + 1);
	auto target = PCD();

	target.pcd = pcd;
	target.voxel_size = voxel_size;

	// Align normals with UP vector
	const Eigen::Vector3d UP_VECTOR(0.0, 1.0, 0.0);
#pragma omp parallel for
	for (int i = 0; i < target.pcd->points_.size(); i++)
	{
		double dotProd = UP_VECTOR.dot(target.pcd->normals_[i]);
		if (dotProd < -0.5)	target.pcd->normals_[i] *= -1.0;
	}

	ComputeFPFH(target);

	m_target.back() = target;
	ComputeDownsamples(m_target);
}

void Registration::SetCandidatePcds(const std::vector<std::shared_ptr<open3d::geometry::PointCloud>> pcds, const double voxel_size)
{
	std::cout << "Uploading candidates...\n";
	m_candidates.resize(pcds.size());

	ProgressBar pb(m_candidates.size());

	for (int i = 0; i < pcds.size(); i++)
	{
		m_candidates[i] = MultiPCD(m_num_downsamples + 1);
		auto candidate = PCD();

		candidate.pcd = pcds[i];
		candidate.voxel_size = voxel_size;

		ComputeFPFH(candidate);

		m_candidates[i].back() = candidate;
		ComputeDownsamples(m_candidates[i]);
		
		pb.Update();
	}
}

std::vector<RegistrationResult> Registration::RANSAC(std::vector<Eigen::Matrix4d>& transforms, double edge_threshold, bool y_lock)
{
	std::vector<RegistrationResult> results(m_candidates.size(), RegistrationResult());
	std::vector<float> fitness(m_candidates.size(), 0.0f);
	std::vector<int> max_iter;
	if (m_num_downsamples == 2)
		max_iter = { 10000, 100000 };
	else
		max_iter = { 100000 };

	// Don't use it for benchmark. 
	/*
	const size_t target_size = m_target.back().pcd->points_.size();
	const size_t min_size = target_size * 0.4f;
	const size_t max_size = target_size * 1.5f;

	std::vector<size_t> candidate_indices = std::vector<size_t>();

	for (int i = 0; i < m_candidates.size(); i++)
	{
		const size_t candidate_size = m_candidates[i].back().pcd->points_.size();

		if (candidate_size >= min_size && candidate_size <= max_size)
			candidate_indices.push_back(static_cast<size_t>(i));
	}
	*/

	std::vector<size_t> candidate_indices = std::vector<size_t>(m_candidates.size());
	std::iota(candidate_indices.begin(), candidate_indices.end(), 0);

	for (int grid_index = 0; grid_index < m_num_downsamples; grid_index++)
	{
		std::cout << "[RANSAC] Voxel size: " << m_downsample_sizes[grid_index] << "\n";
		// Create progress bar
		ProgressBar pb(candidate_indices.size());

		// Execute RANSAC for every candidate poincloud
#pragma omp parallel for
		for (int i = 0; i < static_cast<int>(candidate_indices.size()); i++)
		{
			size_t candidate_index = candidate_indices[i];

			// To compute the distace checker we need a distance threshold. We can use the max of the estimated spacing from both pcds.
			double distanceThreshold = std::max(m_candidates[candidate_index][grid_index].voxel_size, m_target[grid_index].voxel_size) * 1.5;
			open3d::pipelines::registration::CorrespondenceCheckerBasedOnEdgeLength edgeCheck(edge_threshold);
			open3d::pipelines::registration::CorrespondenceCheckerBasedOnDistance distanceCheck(distanceThreshold);
			open3d::pipelines::registration::CorrespondenceCheckerBasedOnNormal normalCheck(0.5236);  // ~30º

			open3d::pipelines::registration::RANSACConvergenceCriteria convergenceCriteria = open3d::pipelines::registration::RANSACConvergenceCriteria();
			convergenceCriteria.max_iteration_ = max_iter[grid_index];

			std::vector<std::reference_wrapper<const open3d::pipelines::registration::CorrespondenceChecker>> checkers = { distanceCheck, edgeCheck, normalCheck };
			
			open3d::pipelines::registration::RegistrationResult res;

			if (y_lock)
			{
				res = open3d::pipelines::registration::RegistrationRANSACBasedOnFeatureMatchingYLock(
					*m_candidates[candidate_index][grid_index].pcd, *m_target[grid_index].pcd,
					*m_candidates[candidate_index][grid_index].fpfh, *m_target[grid_index].fpfh, true, distanceThreshold,
					open3d::pipelines::registration::TransformationEstimationPointToPointYLock(false), 3,
					checkers,
					convergenceCriteria);
			}
			else
			{
				res = open3d::pipelines::registration::RegistrationRANSACBasedOnFeatureMatching(
					*m_candidates[candidate_index][grid_index].pcd, *m_target[grid_index].pcd,
					*m_candidates[candidate_index][grid_index].fpfh, *m_target[grid_index].fpfh, true, distanceThreshold,
					open3d::pipelines::registration::TransformationEstimationPointToPoint(false), 3,
					checkers,
					convergenceCriteria);
			}

			// Compute fitness result. Use the complete pointclouds.
			const double maxCorrespondenceDist = std::max(m_candidates[candidate_index].back().voxel_size, m_target.back().voxel_size) * 1.2;
			auto evalRes = open3d::pipelines::registration::EvaluateRegistration(
				*m_candidates[candidate_index].back().pcd, *m_target.back().pcd,
				maxCorrespondenceDist, res.transformation_
			);

			// Compute pointclouds centroids
			Eigen::Vector3d pcd1Centroid = Eigen::Vector3d::Zero();
			Eigen::Vector3d pcd2Centroid = Eigen::Vector3d::Zero();
			open3d::geometry::PointCloud candidateT(*m_candidates[candidate_index].back().pcd);
			candidateT.Transform(res.transformation_);

			for (int i = 0; i < static_cast<int>(candidateT.points_.size()); i++)
			{
				pcd1Centroid += candidateT.points_[i];
			}
			pcd1Centroid /= static_cast<double>(candidateT.points_.size());

			for (int i = 0; i < static_cast<int>(m_target.back().pcd->points_.size()); i++)
			{
				pcd2Centroid += m_target.back().pcd->points_[i];
			}
			pcd2Centroid /= static_cast<double>(m_target.back().pcd->points_.size());

			double distance = (pcd1Centroid - pcd2Centroid).norm();

			if (!evalRes.correspondence_set_.empty())
			{
				results[candidate_index].result = static_cast<float>(evalRes.fitness_ / (evalRes.inlier_rmse_ + distance + DBL_EPSILON));
				results[candidate_index].fitness = evalRes.fitness_;
				results[candidate_index].rmse = evalRes.inlier_rmse_;
				results[candidate_index].centroid_dist = distance;
				fitness[candidate_index] = results[candidate_index].result;
			}

			// Store resulting transform
			transforms[candidate_index] = res.transformation_;

			// Update progress bar
			pb.Update();
		}

		// Sort results
		sortIndices<float>(fitness, candidate_indices);

		// Try again on best 5 results
		size_t bestHalf = std::min(5ull, candidate_indices.size() >> 1);
		candidate_indices.resize(bestHalf > 0 ? bestHalf : 1);
	}

	return results;
}

RegistrationResult Registration::ICP(Eigen::Matrix4d& out_transform, const Eigen::Matrix4d& init_transform, const int pcd_id, const double max_corres_dist, const int max_iter, const bool use_plane)
{
	const double voxelSize = std::max(m_candidates[pcd_id].back().voxel_size, m_target.back().voxel_size);
	open3d::pipelines::registration::RegistrationResult res;

	if (use_plane)
	{
		auto loss = std::make_shared<open3d::pipelines::registration::TukeyLoss>(1.5 * voxelSize);  // kernel size

		res = open3d::pipelines::registration::RegistrationICP(
			*m_candidates[pcd_id].back().pcd, *m_target.back().pcd, max_corres_dist, init_transform,
			open3d::pipelines::registration::TransformationEstimationPointToPlane(loss),
			open3d::pipelines::registration::ICPConvergenceCriteria(1.0E-6, 1.0E-6, max_iter)
		);
	}
	else
	{
		res = open3d::pipelines::registration::RegistrationICP(
			*m_candidates[pcd_id].back().pcd, *m_target.back().pcd, max_corres_dist, init_transform,
			open3d::pipelines::registration::TransformationEstimationPointToPoint(false),
			open3d::pipelines::registration::ICPConvergenceCriteria(1.0E-6, 1.0E-6, max_iter)
		);
	}

	// Compute pointclouds centroids
	Eigen::Vector3d pcd1Centroid = Eigen::Vector3d::Zero();
	Eigen::Vector3d pcd2Centroid = Eigen::Vector3d::Zero();
	open3d::geometry::PointCloud candidateT(*m_candidates[pcd_id].back().pcd);
	candidateT.Transform(res.transformation_);

	for (int i = 0; i < static_cast<int>(candidateT.points_.size()); i++)
	{
		pcd1Centroid += candidateT.points_[i];
	}
	pcd1Centroid /= static_cast<double>(candidateT.points_.size());

	for (int i = 0; i < static_cast<int>(m_target.back().pcd->points_.size()); i++)
	{
		pcd2Centroid += m_target.back().pcd->points_[i];
	}
	pcd2Centroid /= static_cast<double>(m_target.back().pcd->points_.size());

	double distance = (pcd1Centroid - pcd2Centroid).norm();

	RegistrationResult result = RegistrationResult();

	if (!res.correspondence_set_.empty())
	{
		result.result = static_cast<float>(res.fitness_ / (res.inlier_rmse_ + distance + DBL_EPSILON));
		result.fitness = res.fitness_;
		result.rmse = res.inlier_rmse_;
		result.centroid_dist = distance;
	}

	out_transform = res.transformation_;

	return result;
}

void Registration::ExtractEdges(PCD& pcd)
{
	const std::vector<Eigen::Vector3d>& points = pcd.pcd->points_;
	std::vector<double> curvature(points.size());

	Eigen::MatrixXd mat(3, points.size());
	for (size_t i = 0; i < points.size(); ++i)
	{
		mat.col(i) = points[i];
	}

	open3d::geometry::KDTreeFlann kdtree(mat);

	for (size_t i = 0; i < curvature.size(); ++i)
	{
		std::vector<int> indices;
		std::vector<double> distances;
		Eigen::Vector3d queryPoint = points[i];
		kdtree.SearchRadius(queryPoint, 6.0 * pcd.voxel_size, indices, distances);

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

	std::vector<size_t> selectedPoints;
	for (size_t i = 0; i < points.size(); ++i)
	{
		if (curvature[i] > 0.075)
		{
			selectedPoints.push_back(i);
		}
	}

	PCD newPCD = PCD();
	newPCD.pcd->points_.resize(selectedPoints.size());
	newPCD.pcd->normals_.resize(selectedPoints.size());
	newPCD.fpfh->Resize(pcd.fpfh->Dimension(), selectedPoints.size());
	newPCD.voxel_size = pcd.voxel_size;

#pragma omp parallel for
	for (int i = 0; i < selectedPoints.size(); i++)
	{
		newPCD.pcd->points_[i] = points[selectedPoints[i]];
		newPCD.pcd->normals_[i] = pcd.pcd->normals_[selectedPoints[i]];
		newPCD.fpfh->data_.col(i) = pcd.fpfh->data_.col(selectedPoints[i]);
	}

	pcd = newPCD;
}

size_t Registration::HashPoint(const Eigen::Vector3d& vec, const double& precision)
{
	double x = std::round(vec[0] / precision) * precision;
	double y = std::round(vec[1] / precision) * precision;
	double z = std::round(vec[2] / precision) * precision;

	// Combine vector components
	return std::hash<double>()(x) ^
		(std::hash<double>()(y) << 1) ^
		(std::hash<double>()(z) << 2);
}

Registration::PCD Registration::ReducePoints(const PCD& pcd, const double voxel_size)
{
	std::unordered_set<size_t> regularGrid;
	const std::vector<Eigen::Vector3d>& points = pcd.pcd->points_;
	const std::vector<Eigen::Vector3d>& normals = pcd.pcd->normals_;

	std::vector<size_t> selectedIndices = std::vector<size_t>();

	for (size_t i = 0; i < points.size(); i++)
	{
		size_t hash = HashPoint(points[i], voxel_size);

		if (regularGrid.find(hash) == regularGrid.end())
		{
			selectedIndices.push_back(i);
			regularGrid.insert(hash);
		}
	}

	PCD newPCD = PCD();
	newPCD.pcd->points_.resize(selectedIndices.size());
	newPCD.pcd->normals_.resize(selectedIndices.size());
	newPCD.fpfh->Resize(pcd.fpfh->Dimension(), selectedIndices.size());

#pragma omp parallel for
	for (int i = 0; i < static_cast<int>(selectedIndices.size()); i++)
	{
		newPCD.pcd->points_[i] = points[selectedIndices[i]];
		newPCD.pcd->normals_[i] = normals[selectedIndices[i]];
		newPCD.fpfh->data_.col(i) = pcd.fpfh->data_.col(selectedIndices[i]);
	}

	newPCD.voxel_size = voxel_size;

	return newPCD;
}

void Registration::ComputeDownsamples(MultiPCD& pcds)
{
#pragma omp parallel for
	for (int i = 0; i < m_num_downsamples; i++)
	{
		pcds[i] = ReducePoints(pcds.back(), m_downsample_sizes[i]);

		// Extract edges
		// Only extract edges for the smallest downsample size (more precision)
		if ((i == (m_num_downsamples - 1)) && m_extract_edges)
			ExtractEdges(pcds[i]);
	}
}

void Registration::ComputeFPFH(PCD& pcd)
{
	double radius_feature = pcd.voxel_size * 5.0;
	pcd.fpfh = open3d::pipelines::registration::ComputeFPFHFeature(*(pcd.pcd),
		open3d::geometry::KDTreeSearchParamHybrid(radius_feature, 100));
}
