#pragma once

#include <vector>

#include "mesh.h"
#include "pcd.h"

/// <summary>
/// Divide a given mesh into multiple spaces and compute their point cloud.
/// </summary>
/// <param name="mesh">--> The mesh to divide.</param>
/// <param name="probeStep">--> Distance between each probe in every axis (x, y, z).</param>
/// <param name="numRaysPerProbe">--> Number of rays to be traced from each probe against the mesh.</param>
/// <returns>The resulting point clouds from the divided mesh.</returns>
std::vector<std::shared_ptr<Geometry::PCD>> RoomDivision(Geometry::Mesh& mesh, float probeStep, uint32_t numRaysPerProbe);
