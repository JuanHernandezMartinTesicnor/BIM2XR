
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
#include "boundingBoxGrid.h"
#include "open3d/geometry/KDTreeFlann.h"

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
    Eigen::Vector3f bbExtent = mainBB.GetExtent();
    uint32_t xDiv = (uint32_t)std::floor(bbExtent[0] / stepDistance);
    uint32_t yDiv = (uint32_t)std::floor(bbExtent[1] / stepDistance);
    uint32_t zDiv = (uint32_t)std::floor(bbExtent[2] / stepDistance);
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

    BBGridIndex bbIndex;        // Accel struct
    bbIndex.Build(finalBBs, stepDistance);

    std::cout << "Initial BBs: " << subBBs.size() << "\n";
    std::cout << "Final BBs: " << finalBBs.size() << "\n";

    // 3. Compute number of probes given a certain step and the final bounding boxes
    int numProbesX = std::floor(bbExtent[0] / probeStep);
    int numProbesY = std::floor(bbExtent[1] / probeStep);
    int numProbesZ = std::floor(bbExtent[2] / probeStep);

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

                if (IsInGrid(probe, finalBBs, bbIndex))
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
    std::cout << "Samples per probe: " << numRaysPerProbe << "\n";

    // 5. Visibility. Cluster probes together given their visibility.
    Raytracer rt;
    rt.LoadData(mesh);

    std::vector<int> clusterIDs(probes.size(), -1); // -1 = Not assigned
    std::vector<std::vector<Eigen::Vector3f>> clusterProbes;
    clusterProbes.reserve(10);

    uint32_t numClusters = 0;
    uint32_t checkerID;

    std::queue<uint32_t> queue;
    queue.push(0);

    while (!queue.empty())
    {
        checkerID = queue.front();
        queue.pop();

        // If not in a cluster, assign to a new one
        if (clusterIDs[checkerID] == -1)
        {
            clusterIDs[checkerID] = numClusters;
            clusterProbes.emplace_back(); // New cluster
            clusterProbes.back().push_back(probes[checkerID]);
            numClusters++;
        }

        uint32_t numVisible = 0;

        // Filter unassigned probes other than checker
        std::vector<int> candidates;
        for (int i = 0; i < probes.size(); ++i)
        {
            if (i != checkerID && clusterIDs[i] == -1)
                candidates.push_back(i);
        }

        // Raytrace candidates
        std::vector<Intersection> results(candidates.size());
        #pragma omp parallel for
        for (int k = 0; k < candidates.size(); ++k)
        {
            int i = candidates[k];
            Eigen::Vector3f dir = probes[i] - probes[checkerID];
            Ray ray(probes[checkerID], dir);
            rt.RayIntersect(ray, results[k]);
        }

        // Evaluate results and assign to cluster if visible
        for (int k = 0; k < candidates.size(); ++k)
        {
            int i = candidates[k];
            float dist = (probes[i] - probes[checkerID]).norm();

            if (results[k].dist > dist)
            {
                clusterIDs[i] = clusterIDs[checkerID];
                queue.push(i);
                clusterProbes[clusterIDs[checkerID]].push_back(probes[i]);
                numVisible++;
            }
        }

        // Find next unassigned probe if none visible was found
        if (numVisible == 0 && queue.empty())
        {
            for (uint32_t id = 0; id < probes.size(); ++id)
            {
                if (clusterIDs[id] == -1)
                {
                    queue.push(id);
                    break;
                }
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

        coverage /= (float)clusterProbes[i].size();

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
        if (bb.GetXLength() >= 1.0f && bb.GetYLength() >= 1.0f && bb.GetZLength() >= 2.0f)
        {
            filteredPCDs.push_back(pcds[i]);
        }
    }

    filteredPCDs.shrink_to_fit();
    /*
    // 9. Extract edges 
    #pragma omp parallel for
    for (int i = 0; i < filteredPCDs.size(); i++)
    {
        const std::vector<Eigen::Vector3f>& points = filteredPCDs[i]->GetPoints();
        std::vector<double> curvature(points.size());

        Eigen::MatrixXd mat(3, points.size());
        for (size_t i = 0; i < points.size(); ++i) {
            mat.col(i) = points[i].cast<double>();
        }

        open3d::geometry::KDTreeFlann kdtree(mat);

        for (size_t i = 0; i < curvature.size(); ++i)
        {
            std::vector<int> indices;
            std::vector<double> distances;
            Eigen::Vector3d queryPoint = points[i].cast<double>();
            kdtree.SearchKNN(queryPoint, 30, indices, distances);

            Eigen::MatrixXd neighbors(3, indices.size());
            for (size_t j = 0; j < indices.size(); ++j) {
                neighbors.col(j) = mat.col(indices[j]);
            }

            Eigen::Vector3d mean = neighbors.rowwise().mean();
            Eigen::MatrixXd centered = neighbors.colwise() - mean;
            Eigen::Matrix3d cov = centered * centered.transpose();

            Eigen::SelfAdjointEigenSolver<Eigen::Matrix3d> solver(cov);
            Eigen::Vector3d evals = solver.eigenvalues();

            // Smallest eigen value / sum of eigen values
            curvature[i] = evals(0) / evals.sum();
        }

        std::shared_ptr<Geometry::PCD> edgePcd = std::make_shared<Geometry::PCD>();
        for (size_t i = 0; i < points.size(); ++i) {
            if (curvature[i] > 0.075)
            {
                edgePcd->AddPoint(points[i]);
            }
        }

        filteredPCDs[i] = edgePcd;
    }
    */
    // 10. Reduce cloud density
    const size_t maxPoints = 5000;
    #pragma omp parallel for
    for (int i = 0; i < filteredPCDs.size(); i++)
    {
        filteredPCDs[i]->DownSample(0.075f);
        /*
        if (filteredPCDs[i]->GetPoints().size() > maxPoints)
        {
            filteredPCDs[i]->ReducePoints(maxPoints);
        }
        */
    }

    return filteredPCDs;
}
