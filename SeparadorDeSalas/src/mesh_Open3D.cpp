#include "mesh_Open3D.h"

#include "open3d/geometry/TriangleMesh.h"
#include "open3d/io/TriangleMeshIO.h"
#include "triangle.h"

using namespace Geometry;

MeshOpen3D::MeshOpen3D(const std::string& path)
{
	std::shared_ptr<open3d::geometry::TriangleMesh> mesh = open3d::io::CreateMeshFromFile(path);
	mesh->ComputeTriangleNormals();

	m_Vertices = std::vector<Eigen::Vector3f>(mesh->vertices_.size());
	m_Triangles = std::vector<Triangle>(mesh->triangles_.size());
	float surfaceArea = 0.0f;

	// Cast double data to float
#pragma omp parallel for
	for (int i = 0; i < m_Vertices.size(); i++)
	{
		m_Vertices[i][0] = (float)mesh->vertices_[i][0];
		m_Vertices[i][1] = (float)mesh->vertices_[i][1];
		m_Vertices[i][2] = (float)mesh->vertices_[i][2];
	}

#pragma omp parallel for reduction(+:surfaceArea)
	for (int i = 0; i < m_Triangles.size(); i++)
	{
		Eigen::Vector3f triNormal;
		triNormal[0] = (float)mesh->triangle_normals_[i][0];
		triNormal[1] = (float)mesh->triangle_normals_[i][1];
		triNormal[2] = (float)mesh->triangle_normals_[i][2];

		m_Triangles[i] = Triangle(mesh->triangles_[i], m_Vertices, triNormal);
		surfaceArea += m_Triangles[i].GetArea();
	}
	m_SurfaceArea = surfaceArea;
}
