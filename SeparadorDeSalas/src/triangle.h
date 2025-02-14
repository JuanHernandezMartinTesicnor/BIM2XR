#pragma once

#include <vector>

#include "Eigen/Dense"

class Triangle
{
public:
	Triangle() = default;
	Triangle(const Eigen::Vector3i& verticesIds, const std::vector<Eigen::Vector3f>& vertices, const Eigen::Vector3f& normal);
	~Triangle() = default;

	uint32_t operator[](const uint32_t index) const
	{
		return (uint32_t) m_Vertices[index];
	}

	Eigen::Vector3i GetVerticesIds() const { return m_Vertices; }
	Eigen::Vector3f GetCenter() const { return m_Center; }
	Eigen::Vector3f GetNormal() const { return m_Normal; }
	float GetArea() const { return m_Area; }

	void SetVerticesIds(Eigen::Vector3i vertIDs) { m_Vertices = vertIDs; }

private:
	Eigen::Vector3i m_Vertices;
	Eigen::Vector3f m_Center;
	Eigen::Vector3f m_Normal;
	float m_Area;

};