#pragma once

#include <Eigen/Dense>
#include <unordered_map>
#include <vector>
#include <cmath>
#include "boundingBox.h"

struct BBGridIndex
{
    Eigen::Vector3f origin;
    float cellSize;
    int xCells, yCells, zCells;

    std::unordered_map<uint64_t, std::vector<int>> grid;

    uint64_t Hash(int x, int y, int z) const {
        return ((uint64_t)x << 40) | ((uint64_t)y << 20) | (uint64_t)z;
    }

    void Build(const std::vector<BoundingBox>& BBs, float cellSize_)
    {
        origin = Eigen::Vector3f::Zero();
        cellSize = cellSize_;
        grid.clear();

        BoundingBox globalBB;
        for (const auto& bb : BBs) {
            globalBB.AddPoint(bb.GetMinCoord());
            globalBB.AddPoint(bb.GetMaxCoord());
        }

        origin = globalBB.GetMinCoord();
        Eigen::Vector3f extent = globalBB.GetExtent();
        xCells = std::ceil(extent.x() / cellSize);
        yCells = std::ceil(extent.y() / cellSize);
        zCells = std::ceil(extent.z() / cellSize);

        for (int i = 0; i < BBs.size(); ++i)
        {
            const auto& bb = BBs[i];
            Eigen::Vector3f min = bb.GetMinCoord();
            Eigen::Vector3f max = bb.GetMaxCoord();

            int x0 = (int)((min.x() - origin.x()) / cellSize);
            int y0 = (int)((min.y() - origin.y()) / cellSize);
            int z0 = (int)((min.z() - origin.z()) / cellSize);
            int x1 = (int)((max.x() - origin.x()) / cellSize);
            int y1 = (int)((max.y() - origin.y()) / cellSize);
            int z1 = (int)((max.z() - origin.z()) / cellSize);

            for (int x = x0; x <= x1; ++x)
                for (int y = y0; y <= y1; ++y)
                    for (int z = z0; z <= z1; ++z)
                        grid[Hash(x, y, z)].push_back(i);
        }
    }

    std::vector<int> GetCandidateBBs(const Eigen::Vector3f& point) const
    {
        int x = (int)((point.x() - origin.x()) / cellSize);
        int y = (int)((point.y() - origin.y()) / cellSize);
        int z = (int)((point.z() - origin.z()) / cellSize);

        auto it = grid.find(Hash(x, y, z));
        if (it != grid.end())
            return it->second;
        else
            return {};
    }
};

inline bool IsInGrid(const Eigen::Vector3f& point, const std::vector<BoundingBox>& BBs, const BBGridIndex& index)
{
    for (int i : index.GetCandidateBBs(point))
    {
        if (BBs[i].Contains(point))
            return true;
    }
    return false;
}
