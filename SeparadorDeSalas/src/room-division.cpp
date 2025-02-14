
#include "room-division.h"

#include <iostream>
#include <unordered_map>
#include <queue>

#include "utils.h"
#include "raytrace.h"
#include "mesh_Open3D.h"


std::vector<std::shared_ptr<Geometry::PCD>> RoomDivision(Geometry::Mesh& mesh, float probeStep, uint32_t numRaysPerProbe)
{
    // 1. Compute AABB. Get min and max coordinate.
    Eigen::Vector3f minCoord(INFINITY, INFINITY, INFINITY);
    Eigen::Vector3f maxCoord(-minCoord);

    for (int i = 0; i < mesh.GetVertices().size(); i++)
    {
        Eigen::Vector3f vert = mesh.GetVertices()[i];

        if (vert[0] < minCoord[0]) minCoord[0] = vert[0];
        else if (vert[0] > maxCoord[0]) maxCoord[0] = vert[0];

        if (vert[1] < minCoord[1]) minCoord[1] = vert[1];
        else if (vert[1] > maxCoord[1]) maxCoord[1] = vert[1];

        if (vert[2] < minCoord[2]) minCoord[2] = vert[2];
        else if (vert[2] > maxCoord[2]) maxCoord[2] = vert[2];
    }

    std::cout << "Min coord: " << minCoord[0] << " " << minCoord[1] << " " << minCoord[2] << "\n";
    std::cout << "Max coord: " << maxCoord[0] << " " << maxCoord[1] << " " << maxCoord[2] << "\n";

    // 2. Compute number of probes given a certain step.
    int numProbesX = std::floor((maxCoord[0] - minCoord[0]) / probeStep);
    int numProbesY = std::floor((maxCoord[1] - minCoord[1]) / probeStep);
    int numProbesZ = std::floor((maxCoord[2] - minCoord[2]) / probeStep);

    std::cout << "Step: " << probeStep << "\n";
    std::cout << "Total visibility probes: " << numProbesX * numProbesY * numProbesZ << "\n";

    std::vector<Eigen::Vector3f> probes(numProbesX * numProbesY * numProbesZ);
    float x, y, z;
    x = minCoord[0] + probeStep;

    // 3. Compute probes position.
    for (int i = 0; i < numProbesX; i++)
    {
        y = minCoord[1] + probeStep;
        for (int j = 0; j < numProbesY; j++)
        {
            z = minCoord[2] + probeStep;
            for (int k = 0; k < numProbesZ; k++)
            {
                int index = k + j * numProbesZ + i * numProbesY * numProbesZ;
                probes[index] = Eigen::Vector3f(x, y, z);
                z += probeStep;
            }
            y += probeStep;
        }
        x += probeStep;
    }

    // 4. Raytrace from every probe and store which triangles are intersected. (NOT USED RIGHT NOW)
    Raytracer rt;
    rt.LoadData(mesh);
    /*
    std::vector<std::unordered_set<uint32_t>> probesTriangles(probes.size(), std::unordered_set<uint32_t>());

    // Initialize random seed
    srand(time(0));

#pragma omp parallel for
    for (int i = 0; i < probes.size(); i++)
    {
        for (int j = 0; j < numRaysPerProbe; j++)
        {
            float sampleX = rand() * dInvRandMax;
            float sampleY = rand() * dInvRandMax;

            // Sample the uniform sphere
            float theta = PI * sampleX;
            float phi = 2.0f * PI * sampleY;

            Eigen::Vector3f direction;
            direction[0] = sin(theta) * cos(phi);
            direction[1] = sin(theta) * sin(phi);
            direction[2] = cos(theta);

            // Throw ray
            Ray ray(probes[i], direction);
            Intersection res;
            rt.RayIntersect(ray, res);
            
            if (res.hit)
            {
                if (ray.dir.dot(mesh.GetTriangles()[res.primID].GetNormal()) < EPSILON)
                    probesTriangles[i].insert(res.primID);
            }
        }
    }
    */

    // 5. Visibility. Cluster probes together given their visibility. 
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
        for (int i = 0; i < probes.size(); i++)
        {
            if (checkerID != (uint32_t)i && clusters.find(i) == clusters.end())
            {
                float probesDist = PointDistance(probes[checkerID], probes[i]);

                Ray ray(probes[checkerID], (probes[i] - probes[checkerID]).normalized());
                Intersection res;

                rt.RayIntersect(ray, res);

                if (res.dist > probesDist)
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

    // 6. Get the clusters PCDs
    std::vector<std::shared_ptr<Geometry::PCD>> pcds(numClusters);
    Geometry::RaytraceRoomsClouds(pcds, mesh, clusterProbes, numRaysPerProbe);

    return pcds;
}
