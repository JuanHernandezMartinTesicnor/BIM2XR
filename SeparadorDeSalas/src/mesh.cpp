#include "mesh.h"

#include "utils.h"

#include <unordered_map>

using namespace Geometry;

Mesh::Mesh(std::vector<Triangle> triangles, std::vector<Eigen::Vector3f> vertices)
{
    m_Triangles = triangles;
    m_Vertices = vertices;
    float surfaceArea = 0.0f;
#pragma omp parallel for reduction(+:surfaceArea)
    for (int i = 0; i < m_Triangles.size(); i++)
    {
        surfaceArea += m_Triangles[i].GetArea();
    }
    m_SurfaceArea = surfaceArea;
}

// TODO: Remove de unused vertices
void Mesh::DeleteDuplicateVertices(float precision)
{
    size_t numVertices = m_Vertices.size();
    float precMult = pow(10.0f, precision);
    uint32_t deletedVertices = 0;

    std::unordered_map<Triad<int>, uint32_t> uniqueVertexMap;     // Store a unique m_Vertices ids
    std::vector<std::vector<uint32_t>> triUseVertex = std::vector<std::vector<uint32_t>>(numVertices);  // Store which triangle uses each vertex

    for (size_t i = 0; i < numVertices; i++) triUseVertex[i].reserve(2);

    for (size_t i = 0; i < m_Triangles.size(); i++)
    {
        triUseVertex[m_Triangles[i].GetVerticesIds()[0]].push_back(i);
        triUseVertex[m_Triangles[i].GetVerticesIds()[1]].push_back(i);
        triUseVertex[m_Triangles[i].GetVerticesIds()[2]].push_back(i);
    }

    for (size_t i = 0; i < numVertices; i++)
    {
        Triad<int> key((int)(m_Vertices[i][0] * precMult), (int)(m_Vertices[i][1] * precMult), (int)(m_Vertices[i][2] * precMult));

        auto res = uniqueVertexMap.find(key);

        if (res != uniqueVertexMap.end())
        {
            uint32_t uniqueVertex = res->second;
            for (const auto& tri : triUseVertex[i])
            {
                Eigen::Vector3i triVertices = m_Triangles[tri].GetVerticesIds();
                if (triVertices[0] == i) triVertices[0] = uniqueVertex;
                else if (triVertices[1] == i) triVertices[1] = uniqueVertex;
                else if (triVertices[2] == i) triVertices[2] = uniqueVertex;
                m_Triangles[tri].SetVerticesIds(triVertices);
            }
            deletedVertices++;
        }
        else
        {
            uniqueVertexMap[key] = i;
        }
    }
}

void Mesh::ComputeTrianglesAdj()
{
    uint32_t numTris = m_Triangles.size();
    m_TriAdjList = std::vector<std::unordered_set<uint32_t>>(numTris);

    std::unordered_map<Pair<size_t>, std::vector<uint32_t>> map;

    for (uint32_t i = 0; i < numTris; i++)
    {
        Eigen::Vector3i triVertices = m_Triangles[i].GetVerticesIds();

        for (uint8_t j = 0; j < 3; j++)
        {
            Pair<size_t> pair1(triVertices[j % 3], triVertices[(j + 1) % 3]);
            Pair<size_t> pair2(triVertices[(j + 1) % 3], triVertices[j % 3]);

            auto res1 = map.find(pair1);
            auto res2 = map.find(pair2);

            if (res1 != map.end())
            {
                for (const auto& tri : res1->second)
                {
                    m_TriAdjList[i].insert(tri);
                    m_TriAdjList[tri].insert(i);
                }
                res1->second.push_back(i);
                map[pair1] = res1->second;
            }
            else if (res2 != map.end())
            {
                for (const auto& tri : res2->second)
                {
                    m_TriAdjList[i].insert(tri);
                    m_TriAdjList[tri].insert(i);
                }
                res2->second.push_back(i);
                map[pair2] = res2->second;
            }
            else
            {
                std::vector<uint32_t> value;
                value.reserve(3);
                value.push_back(i);
                map[pair1] = value;
            }
        }
    }
}
