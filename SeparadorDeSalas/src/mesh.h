#pragma once

#include "Eigen/core"
#include "triangle.h"

#include <vector>
#include <unordered_set>

namespace Geometry
{
	class Mesh
	{
	public:
		Mesh() = default;
		Mesh(std::vector<Triangle> triangles, std::vector<Eigen::Vector3f> vertices);
		virtual ~Mesh() = default;

		const std::vector<Eigen::Vector3f>& GetVertices() const { return m_Vertices; }
		const std::vector<Triangle>& GetTriangles() const { return m_Triangles; }
		const std::vector<std::unordered_set<uint32_t>>& GetTriAdjList() const { return m_TriAdjList; }
		const float GetSurfaceArea() const { return m_SurfaceArea; }

		void DeleteDuplicateVertices(float preciosion);
		void ComputeTrianglesAdj();

	protected:

		std::vector<Eigen::Vector3f> m_Vertices;
		std::vector<Triangle> m_Triangles;
		std::vector<std::unordered_set<uint32_t>> m_TriAdjList;
		float m_SurfaceArea = 0.0f;
	};
}