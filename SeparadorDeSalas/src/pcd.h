#pragma once

#include "Eigen/core"
#include "mesh.h"

#include <vector>

namespace Geometry
{
	const Eigen::Vector3f DefaultColor = Eigen::Vector3f(1.0f, 0.0f, 0.746f);
	const Eigen::Vector3f ZeroVector = Eigen::Vector3f(0.0f, 0.0f, 0.0f);

	class PCD
	{
	public:
		PCD() = default;
		PCD(const std::vector<Eigen::Vector3f> points);
		PCD(const std::vector<Eigen::Vector3f> points, const std::vector<Eigen::Vector3f> normals);
		PCD(const std::vector<Eigen::Vector3f> points, const std::vector<Eigen::Vector3f> colors, const std::vector<Eigen::Vector3f> normals);
		virtual ~PCD() = default;

		void Reserve(const uint32_t count);
		void AddPoint(const Eigen::Vector3f point, const Eigen::Vector3f color = DefaultColor, const Eigen::Vector3f normal = ZeroVector);
		void PaintUniform(Eigen::Vector3f color);

		void FromMesh(Mesh& mesh, uint32_t numPoints, Eigen::Vector3f color = DefaultColor);
		void ReducePoints(uint32_t maxPoints);
		void DownSample(float precision);

		const std::vector<Eigen::Vector3f>& GetPoints() const { return m_Points; }
		const std::vector<Eigen::Vector3f>& GetColors() const { return m_Colors; }
		const std::vector<Eigen::Vector3f>& GetNormals() const { return m_Normals; }

		void SetPointColor(Eigen::Vector3f color, uint32_t id) { m_Colors[id] = color; }
		void ApplyTransform(const Eigen::Matrix4f& transform);

	protected:
		std::vector<Eigen::Vector3f> m_Points;
		std::vector<Eigen::Vector3f> m_Colors;
		std::vector<Eigen::Vector3f> m_Normals;
	};

	void RaytraceRoomsClouds(std::vector<std::shared_ptr<PCD>>& pcds, Mesh& mesh, std::vector<std::vector<Eigen::Vector3f>> probes, uint32_t numPointsPerProbe);
}