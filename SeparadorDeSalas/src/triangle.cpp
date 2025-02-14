#include "triangle.h"

const float ONE_THIRD = 1.0f / 3.0f;

Triangle::Triangle(const Eigen::Vector3i& verticesIds, const std::vector<Eigen::Vector3f>& vertices, const Eigen::Vector3f& normal)
{
	m_Vertices = verticesIds;

	m_Normal = normal;

	Eigen::Vector3f ab = vertices[m_Vertices[1]] - vertices[m_Vertices[0]];
	Eigen::Vector3f ac = vertices[m_Vertices[2]] - vertices[m_Vertices[0]];
	Eigen::Vector3f crossProd = ab.cross(ac);
	m_Area = 0.5f * powf(crossProd[0] * crossProd[0] + crossProd[1] * crossProd[1] + crossProd[2] * crossProd[2], 0.5f);
	m_Center = (vertices[m_Vertices[0]] + vertices[m_Vertices[1]] + vertices[m_Vertices[2]]) * ONE_THIRD;
}
