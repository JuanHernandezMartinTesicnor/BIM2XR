#include "pcd_Open3D.h"

#include "open3d/geometry/PointCloud.h"
#include "open3d/io/PointCloudIO.h"
#include "utils.h"

Geometry::PCDOpen3D::PCDOpen3D(const std::string& path)
{
	std::shared_ptr<open3d::geometry::PointCloud> pcd = open3d::io::CreatePointCloudFromFile(path);

	m_Points = std::vector<Eigen::Vector3f>(pcd->points_.size());
	m_Colors = std::vector<Eigen::Vector3f>(pcd->points_.size(), RandomColor());
	m_Normals = std::vector<Eigen::Vector3f>(pcd->points_.size(), Eigen::Vector3f(0.0f, 0.0f, 0.0f));

#pragma omp parallel for
	for (int i = 0; i < m_Points.size(); i++)
	{
		m_Points[i][0] = (float)pcd->points_[i][0];
		m_Points[i][1] = (float)pcd->points_[i][1];
		m_Points[i][2] = (float)pcd->points_[i][2];
	}

#pragma omp parallel for
	for (int i = 0; i < pcd->colors_.size(); i++)
	{
		m_Colors[i][0] = (float)pcd->colors_[i][0];
		m_Colors[i][1] = (float)pcd->colors_[i][1];
		m_Colors[i][2] = (float)pcd->colors_[i][2];
	}

#pragma omp parallel for
	for (int i = 0; i < pcd->normals_.size(); i++)
	{
		m_Normals[i][0] = (float)pcd->normals_[i][0];
		m_Normals[i][1] = (float)pcd->normals_[i][1];
		m_Normals[i][2] = (float)pcd->normals_[i][2];
	}
}

void Geometry::PCDOpen3D::Export(std::string& filename)
{
	open3d::geometry::PointCloud o3dPcd = open3d::geometry::PointCloud();
	
	o3dPcd.points_ = std::vector<Eigen::Vector3d>(GetPoints().size());
	o3dPcd.normals_ = std::vector<Eigen::Vector3d>(GetNormals().size());
	o3dPcd.colors_ = std::vector<Eigen::Vector3d>(GetColors().size());

#pragma omp parallel for
	for (int i = 0; i < GetPoints().size(); i++)
	{
		o3dPcd.points_[i][0] = (double)GetPoints()[i][0];
		o3dPcd.points_[i][1] = (double)GetPoints()[i][1];
		o3dPcd.points_[i][2] = (double)GetPoints()[i][2];
	}

#pragma omp parallel for
	for (int i = 0; i < GetColors().size(); i++)
	{
		o3dPcd.colors_[i][0] = (double)GetColors()[i][0];
		o3dPcd.colors_[i][1] = (double)GetColors()[i][1];
		o3dPcd.colors_[i][2] = (double)GetColors()[i][2];
	}
#if 0
#pragma omp parallel for
	for (int i = 0; i < GetNormals().size(); i++)
	{
		o3dPcd.normals_[i][0] = (double)GetNormals()[i][0];
		o3dPcd.normals_[i][1] = (double)GetNormals()[i][1];
		o3dPcd.normals_[i][2] = (double)GetNormals()[i][2];
	}
#else
	// Compute normals with Open3D for better registration results
	// FIX ME: This should NOT be hardcoded
	const double radiusNormal = 0.075 * 2.5;
	const int maxNN = 50;
	o3dPcd.EstimateNormals(open3d::geometry::KDTreeSearchParamHybrid(radiusNormal, maxNN));

#pragma omp parallel for
	for (int i = 0; i < GetNormals().size(); i++)
	{
		Eigen::Vector3d normal;
		normal[0] = (double)GetNormals()[i][0];
		normal[1] = (double)GetNormals()[i][1];
		normal[2] = (double)GetNormals()[i][2];

		// Orient computed normals with ground truth normals
		double dotProd = normal.dot(o3dPcd.normals_[i]);
		if (dotProd < 0.0)	o3dPcd.normals_[i] *= -1.0;

		// Also orient normals with UP vector
		dotProd = UP_VECTOR.dot(o3dPcd.normals_[i]);
		if (dotProd < -0.5)	o3dPcd.normals_[i] *= -1.0;	// Use -0.5 to avoid non-parallel normals (walls)
	}
#endif

	open3d::io::WritePointCloud(filename, o3dPcd);
}
