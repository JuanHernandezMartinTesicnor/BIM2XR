
#include "room-division.h"

#include <iostream>
#include <unordered_map>
#include <queue>
#include <unordered_set>
#include <functional>

#include "utils.h"
#include "raytrace.h"
#include "mesh_Open3D.h"
#include "boundingBox.h"

bool IsInBBs(const std::vector<BoundingBox>& BBs, Eigen::Vector3f point)
{
    for (const BoundingBox& bb : BBs)
    {
        if (bb.Contains(point)) return true;
    }

    return false;
}

std::vector<std::shared_ptr<Geometry::PCD>> RoomDivision(Geometry::Mesh& mesh, float probeStep, uint32_t numRaysPerProbe)
{
    // 1. Compute main AABB.
    BoundingBox mainBB = BoundingBox();

    for (int i = 0; i < mesh.GetVertices().size(); i++)
    {
        mainBB.AddPoint(mesh.GetVertices()[i]);
    }

    // 2. Subdivide main BB into smaller BBs and discard the empty ones
    float stepDistance = 5.0f;  // Distance in meters
    uint32_t xDiv = (uint32_t)std::floor((mainBB.GetMaxCoord()[0] - mainBB.GetMinCoord()[0]) / stepDistance);
    uint32_t yDiv = (uint32_t)std::floor((mainBB.GetMaxCoord()[1] - mainBB.GetMinCoord()[1]) / stepDistance);
    uint32_t zDiv = (uint32_t)std::floor((mainBB.GetMaxCoord()[2] - mainBB.GetMinCoord()[2]) / stepDistance);
    std::vector<BoundingBox> subBBs = mainBB.Subdivide(xDiv, yDiv, zDiv);

    std::vector<BoundingBox> finalBBs;
    finalBBs.reserve(subBBs.size());

    #pragma omp parallel for
    for (int bbIndex = 0; bbIndex < subBBs.size(); bbIndex++)
    {
        BoundingBox& bb = subBBs[bbIndex];
        bool notEmpty = false;
        for (int i = 0; (i < mesh.GetVertices().size()) && !notEmpty; i++)
        {
            if (bb.Contains(mesh.GetVertices()[i]))
            {
                #pragma omp critical
                {
                    finalBBs.push_back(bb);
                    notEmpty = true;
                }
            }
        }
    }

    finalBBs.shrink_to_fit();

    std::cout << "Initial BBs: " << subBBs.size() << "\n";
    std::cout << "Final BBs: " << finalBBs.size() << "\n";

    // 3. Compute number of probes given a certain step and the final bounding boxes
    int numProbesX = std::floor((mainBB.GetMaxCoord()[0] - mainBB.GetMinCoord()[0]) / probeStep);
    int numProbesY = std::floor((mainBB.GetMaxCoord()[1] - mainBB.GetMinCoord()[1]) / probeStep);
    int numProbesZ = std::floor((mainBB.GetMaxCoord()[2] - mainBB.GetMinCoord()[2]) / probeStep);

    std::vector<Eigen::Vector3f> probes;
    probes.reserve(numProbesX * numProbesY * numProbesZ);

    float x, y, z;
    x = mainBB.GetMinCoord()[0] + probeStep;

    // 4. Compute probes position.
    for (int i = 0; i < numProbesX; i++)
    {
        y = mainBB.GetMinCoord()[1] + probeStep;
        for (int j = 0; j < numProbesY; j++)
        {
            z = mainBB.GetMinCoord()[2] + probeStep;
            for (int k = 0; k < numProbesZ; k++)
            {
                Eigen::Vector3f probe = Eigen::Vector3f(x, y, z);

                if (IsInBBs(finalBBs, probe))
                {
                    probes.push_back(probe);
                }

                z += probeStep;
            }
            y += probeStep;
        }
        x += probeStep;
    }

    probes.shrink_to_fit();

    std::cout << "Step: " << probeStep << " m\n";
    std::cout << "Total visibility probes: " << probes.size() << "\n";

    // 5. Visibility. Cluster probes together given their visibility. 
    Raytracer rt;
    rt.LoadData(mesh);

    std::unordered_map<uint32_t, uint32_t> clusters;
    std::vector<std::vector<Eigen::Vector3f>> clusterProbes;
    clusterProbes.reserve(10);
    clusters.reserve(probes.size());
    uint32_t numClusters = 0;
    uint32_t checkerID;

    std::queue<uint32_t> queue;
    queue.push(0);

    while (!queue.empty())
    {
        checkerID = queue.front();
        queue.pop();
        
        // If the probe does not belong to any cluster, create a new one
        if (clusters.find(checkerID) == clusters.end())
        {
            // Add new cluster
            clusters[checkerID] = numClusters;
            clusterProbes.push_back(std::vector<Eigen::Vector3f>());
            clusterProbes[numClusters].reserve(100);
            clusterProbes[numClusters].push_back(probes[checkerID]);
            numClusters++;
        }

        uint32_t numVisible = 0;

        // Check probes visibitily for checkerID probe
        std::vector<Intersection> results(probes.size());
        #pragma omp parallel for
        for (int i = 0; i < probes.size(); i++)
        {
            if (checkerID != (uint32_t)i && clusters.find(i) == clusters.end())
            {
                Ray ray(probes[checkerID], (probes[i] - probes[checkerID]).normalized());

                rt.RayIntersect(ray, results[i]);
            }
        }

        for (int i = 0; i < probes.size(); i++)
        {
            if (checkerID != (uint32_t)i && clusters.find(i) == clusters.end())
            {
                float probesDist = PointDistance(probes[checkerID], probes[i]);
                
                if (results[i].dist > probesDist)
                {
                    clusters[i] = clusters[checkerID];
                    queue.push(i);

                    numVisible++;

                    // Add probe to the list of probes from this cluster
                    clusterProbes[clusters[checkerID]].push_back(probes[i]);
                }
            }
        }
        
        // If checkerID probe does not see any other probe, the queue is empty and there are still not visited probes
        // Check for an unvisited probe to continue the process
        if (numVisible == 0 && queue.empty())
        {
            uint32_t id = 0;
            while (queue.empty() && id < probes.size())
            {
                if (clusters.find(id) == clusters.end())
                {
                    queue.push(id);
                }
                id++;
            }
        }
    }

    std::cout << "Number of clusters: " << numClusters << "\n";

    // 6. Check if the cluster is a posible room with floor and ceiling.
    //    cast rays in the vertical axis to check if there is a ceiling or floor

    std::vector<std::vector<Eigen::Vector3f>> newClusters;
    newClusters.reserve(numClusters);
    Eigen::Vector3f up(0.0f, 1.0f, 0.0f);
    Eigen::Vector3f down(0.0f, -1.0f, 0.0f);
    float threshold = 0.6f;

    #pragma omp parallel for
    for (int i = 0; i < numClusters; i++)
    {
        float coverage = 0.0f;

        for (auto probe : clusterProbes[i])
        {
            Ray rayUp(probe, up);
            Ray rayDown(probe, down);
            Intersection resUp, resDown;

            rt.RayIntersect(rayUp, resUp);
            rt.RayIntersect(rayDown, resDown);

            coverage += (resUp.hit && resDown.hit) ? 1.0f : 0.0f;
        }

        coverage /= (float)clusterProbes.size();

        #pragma omp critical
        if (coverage >= threshold)
        {
            newClusters.push_back(clusterProbes[i]);
        }
    }

    newClusters.shrink_to_fit();
    clusterProbes = newClusters;
    numClusters = newClusters.size();

    // 7. Get the clusters PCDs
    std::vector<std::shared_ptr<Geometry::PCD>> pcds(numClusters);
    Geometry::RaytraceRoomsClouds(pcds, mesh, clusterProbes, numRaysPerProbe);

    // 8. Filter pcds. Delete too small pcds in any dimension. 
    //    Delete pcds that are too small to be actual rooms.
    std::vector<std::shared_ptr<Geometry::PCD>> filteredPCDs;
    filteredPCDs.reserve(numClusters);

    #pragma omp parallel for
    for (int i = 0; i < numClusters; i++)
    {
        BoundingBox bb = BoundingBox();

        for (auto point : pcds[i]->GetPoints())
        {
            bb.AddPoint(point);
        }

        #pragma omp critical
        if (bb.GetXLength() >= 1.5f && bb.GetYLength() >= 1.5f && bb.GetZLength() >= 2.0f)
        {
            filteredPCDs.push_back(pcds[i]);
        }
    }

    filteredPCDs.shrink_to_fit();

    // 9. Reduce cloud density
    const size_t maxPoints = 5000;
    #pragma omp parallel for
    for (int i = 0; i < filteredPCDs.size(); i++)
    {
        filteredPCDs[i]->DownSample(0.1f);
        /*
        if (filteredPCDs[i]->GetPoints().size() > maxPoints)
        {
            filteredPCDs[i]->ReducePoints(maxPoints);
        }
        */
    }

    return filteredPCDs;
}
