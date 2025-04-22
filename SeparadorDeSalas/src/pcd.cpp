#include "pcd.h"

#include "Eigen/core"
#include "utils.h"
#include "raytrace.h"

#include <stdlib.h>
#include <time.h>
#include <iostream>
#include <random>
#include <limits>
#include <utility>

namespace Geometry
{
	void RaytraceRoomsClouds(std::vector<std::shared_ptr<PCD>>& pcds, Mesh& mesh, std::vector<std::vector<Eigen::Vector3f>> probes, uint32_t numPointsPerProbe)
	{
		// Initialize random seed
		srand(time(0));

		// Init ray tracer
		Raytracer rt;
		rt.LoadData(mesh);

		std::cout << "Raytracing rooms...\n";

		#pragma omp parallel for
		for (int i = 0; i < probes.size(); i++)
		{
			std::vector<Eigen::Vector3f> points;
			std::vector<Eigen::Vector3f> normals;
			points.reserve(numPointsPerProbe * probes.size());
			normals.reserve(numPointsPerProbe * probes.size());

			for (int j = 0; j < probes[i].size(); j++)
			{
				Eigen::Vector3f probe = probes[i][j];
				for (size_t n = 0; n < numPointsPerProbe; n++)
				{
					float sampleX = rand() * fInvRandMax;
					float sampleY = rand() * fInvRandMax;

					// Sample the uniform sphere
					float theta = PI * sampleX;
					float phi = 2.0f * PI * sampleY;

					Eigen::Vector3f direction;
					direction[0] = sin(theta) * cos(phi);
					direction[1] = sin(theta) * sin(phi);
					direction[2] = cos(theta);

					// Throw ray
					Ray ray(probe, direction);
					Intersection res;
					//res = RayIntersect(ray, walls, tris, vertices);
					rt.RayIntersect(ray, res);
					//std::cout << res.dist << "\t [" << res.point[0] << " " << res.point[1] << " " << res.point[2] << "] \t" << res.hit << "\n";
					if (res.hit)
					{
						points.push_back(res.point);
						normals.push_back(res.normal);
					}
					//else points.push_back(probe + direction);
				}
			}

			points.shrink_to_fit();
			normals.shrink_to_fit();

			pcds[i] = std::shared_ptr<PCD>(new PCD(points, normals));
			pcds[i]->PaintUniform(Eigen::Vector3f(rand() * fInvRandMax, rand() * fInvRandMax, rand() * fInvRandMax));
			#pragma omp critical
			std::cout << "\tRoom " << i << " has been raytraced\n";
		}

		std::cout << "Done raytracing rooms\n\n";
	}

	PCD::PCD(const std::vector<Eigen::Vector3f> points)
	{
		m_Points = points;
		m_Colors = std::vector<Eigen::Vector3f>(m_Points.size(), DefaultColor);
		m_Normals = std::vector<Eigen::Vector3f>(m_Points.size(), ZeroVector);
	}

	PCD::PCD(const std::vector<Eigen::Vector3f> points, const std::vector<Eigen::Vector3f> normals)
	{
		m_Points = points;
		m_Colors = std::vector<Eigen::Vector3f>(m_Points.size(), DefaultColor);
		m_Normals = normals;
	}

	PCD::PCD(const std::vector<Eigen::Vector3f> points, const std::vector<Eigen::Vector3f> colors, const std::vector<Eigen::Vector3f> normals)
	{
		m_Points = points;
		m_Colors = colors;
		m_Normals = normals;
	}

	void PCD::Reserve(const uint32_t count)
	{
		m_Points.reserve(count);
		m_Colors.reserve(count);
		m_Normals.reserve(count);
	}

	void PCD::AddPoint(const Eigen::Vector3f point, const Eigen::Vector3f color, const Eigen::Vector3f normal)
	{
		m_Points.push_back(point);
		m_Colors.push_back(color);
		m_Normals.push_back(normal);
	}

	void PCD::PaintUniform(Eigen::Vector3f color)
	{
		m_Colors = std::vector<Eigen::Vector3f>(m_Points.size(), color);
	}

	void PCD::FromMesh(Mesh& mesh, uint32_t numPoints, Eigen::Vector3f color)
	{
		std::vector<Triangle> tris = mesh.GetTriangles();
		std::vector<Eigen::Vector3f> vertices = mesh.GetVertices();
		m_Points = std::vector<Eigen::Vector3f>(numPoints);
		m_Colors = std::vector<Eigen::Vector3f>(numPoints);
		m_Normals = std::vector<Eigen::Vector3f>(numPoints);
		float invTotalArea;

		// Initialize random seed
		srand(time(0));

		invTotalArea = 1.0f / mesh.GetSurfaceArea();

		float error = 0.0f;
		uint32_t pointsCount = 0;
		for (int i = 0; i < tris.size(); i++)
		{
			float fWallPoints = tris[i].GetArea() * invTotalArea * (float)numPoints;
			float rWallPoints = std::roundf(fWallPoints + error);
			error += fWallPoints - rWallPoints;

#pragma omp parallel for
			for (int j = 0; j < (int)rWallPoints; j++)
			{
				float u = rand() * fInvRandMax;
				float v = rand() * fInvRandMax;

				if (u + v > 1.0f)
				{
					u = 1.0f - u;
					v = 1.0f - v;
				}

				float w = 1.0f - u - v;

				m_Points[j + pointsCount] = vertices[tris[i][0]] * u + vertices[tris[i][1]] * v + vertices[tris[i][2]] * w;
				m_Colors[j + pointsCount] = color;
				m_Normals[j + pointsCount] = tris[i].GetNormal();
			}

			pointsCount += rWallPoints;
		}
	}

	// Farthest (or furthest) point sampling
	void PCD::ReducePoints(uint32_t maxPoints)
	{
		const size_t cloudPoints = m_Points.size();
		std::vector<size_t> selected;
		std::vector<double> minDistances(cloudPoints, std::numeric_limits<double>::max());

		std::mt19937 rng(42);
		std::uniform_int_distribution<size_t> dist(0, cloudPoints - 1);
		size_t firstIndex = dist(rng);

		selected.push_back(firstIndex);
		minDistances[firstIndex] = 0.0;

		for (size_t i = 1; i < maxPoints; ++i) {
			const auto& refPoint = m_Points[selected.back()];

			// Actualizar minDistances en paralelo
			#pragma omp parallel for schedule(static)
			for (int j = 0; j < static_cast<int>(cloudPoints); ++j) {
				if (minDistances[j] > 0.0) {
					double dist2 = (m_Points[j] - refPoint).squaredNorm();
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

			selected.push_back(bestIdx);
			minDistances[bestIdx] = 0.0;
		}

		std::vector<Eigen::Vector3f> newPoints;
		newPoints.reserve(maxPoints);
		std::vector<Eigen::Vector3f> newNormals;
		newNormals.reserve(maxPoints);

		for (const auto& id : selected)
		{
			newPoints.push_back(m_Points[id]);
			newNormals.push_back(m_Normals[id]);
		}

		m_Points = newPoints;
		m_Normals = newNormals;
		m_Colors.resize(maxPoints);
	}

	size_t HashPoint(const Eigen::Vector3f& vec, const float& precision)
	{
		float x = std::roundf(vec[0] / precision) * precision;
		float y = std::roundf(vec[1] / precision) * precision;
		float z = std::roundf(vec[2] / precision) * precision;

		// Combine vector components
		return std::hash<float>()(x) ^
			(std::hash<float>()(y) << 1) ^
			(std::hash<float>()(z) << 2);
	}

	void PCD::DownSample(float precision)
	{
		std::unordered_set<size_t> regularGrid;

		std::vector<Eigen::Vector3f> newPoints;
		newPoints.reserve(m_Points.size());
		std::vector<Eigen::Vector3f> newColors;
		newColors.reserve(m_Points.size());
		std::vector<Eigen::Vector3f> newNormals;
		newNormals.reserve(m_Points.size());

		for (int i = 0; i < m_Points.size(); i++)
		{
			size_t hash = HashPoint(m_Points[i], precision);
			if (regularGrid.find(hash) == regularGrid.end())
			{
				newPoints.push_back(m_Points[i]);
				newColors.push_back(m_Colors[i]);
				newNormals.push_back(m_Normals[i]);

				regularGrid.insert(hash);
			}
		}

		#pragma omp critical
		{
			std::cout << "(Previous points: " << m_Points.size() << ") (New points: " << newPoints.size() << ")\n";
		}

		newPoints.shrink_to_fit();
		newColors.shrink_to_fit();
		newNormals.shrink_to_fit();

		m_Points = newPoints;
		m_Colors = newColors;
		m_Normals = newNormals;
	}

	void PCD::ApplyTransform(const Eigen::Matrix4f& transform)
	{
		Eigen::Transform<float, 3, Eigen::Affine> T(transform);

		#pragma omp parallel for
		for (int i = 0; i < m_Points.size(); i++)
		{
			m_Points[i] = T * m_Points[i];
		}
	}
}