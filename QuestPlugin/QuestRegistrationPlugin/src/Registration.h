#pragma once

#include "Eigen/core"
#include "open3d/geometry/PointCloud.h"
#include "open3d/pipelines/registration/Feature.h"

struct RegistrationResult
{
	float result;
	double fitness;
	double rmse;
	double centroid_dist;

	RegistrationResult()
	{
		result = 0.0f;
		fitness = 0.0;
		rmse = 0.0;
		centroid_dist = 0.0;
	}
};

class Registration
{
public:
	Registration(const std::vector<double> downsample_sizes, const bool extract_edges);

	void SetTargetPcd(const std::shared_ptr<open3d::geometry::PointCloud> pcd, const double voxel_size);
	void SetCandidatePcds(const std::vector<std::shared_ptr<open3d::geometry::PointCloud>> pcds, const double voxel_size);

	std::vector<RegistrationResult> RANSAC(std::vector<Eigen::Matrix4d>& transforms, double edge_threshold, bool y_lock = false);
	RegistrationResult ICP(Eigen::Matrix4d& out_transform, const Eigen::Matrix4d& init_transform, const int pcd_id, const double max_corres_dist, const int max_iter, const bool use_plane = true);

private:
	struct PCD
	{
		std::shared_ptr<open3d::geometry::PointCloud> pcd;
		std::shared_ptr<open3d::pipelines::registration::Feature> fpfh;
		double voxel_size;

		PCD()
		{
			pcd = std::make_shared<open3d::geometry::PointCloud>();
			fpfh = std::make_shared<open3d::pipelines::registration::Feature>();
			voxel_size = 0.0;
		}
	};
	typedef std::vector<PCD> MultiPCD;

	MultiPCD m_target;
	std::vector<MultiPCD> m_candidates;

	size_t m_num_downsamples;
	std::vector<double> m_downsample_sizes;
	bool m_extract_edges;

	void ExtractEdges(PCD& pcd);
	size_t HashPoint(const Eigen::Vector3d& vec, const double& precision);
	PCD ReducePoints(const PCD& pcd, const double voxel_size);
	void ComputeDownsamples(MultiPCD& pcds);
	void ComputeFPFH(PCD& pcd);
	template <typename T>
	void sortIndices(const std::vector<T>& v, std::vector<size_t>& indices);
};

// https://stackoverflow.com/questions/1577475/c-sorting-and-keeping-track-of-indexes
template<typename T>
inline void Registration::sortIndices(const std::vector<T>& v, std::vector<size_t>& indices)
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
