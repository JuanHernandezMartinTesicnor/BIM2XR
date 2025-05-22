#pragma once

#include "PCDRegistration.g.h"

#include "Eigen/core"
#include "open3d/geometry/PointCloud.h"
#include "open3d/pipelines/registration/Feature.h"

namespace winrt::BIM2XRUnityPlugin::implementation
{
    struct PCD
    {
        open3d::geometry::PointCloud pcd;
        open3d::pipelines::registration::Feature fpfh;
        double estimatedSpacing;

        PCD()
        {
            pcd = open3d::geometry::PointCloud();
            fpfh = open3d::pipelines::registration::Feature();
            estimatedSpacing = 0.0;
        }
    };
    typedef std::vector<PCD> MultiPCD;

    struct PCDRegistration : PCDRegistrationT<PCDRegistration>
    {
        PCDRegistration() = default;

        void SetDownsamplingSizes(array_view<const UINT32> downsampleSizes);
        void SetTargetPCD(array_view<const double> vertices);
        void GetTargetPCD(array_view<double> vertices);
        void AddCandidatePCD(array_view<const double> vertices);
        com_array<float> GetCandidatePCD(int index);
        com_array<float> RANSAC(array_view<double> transform, double correspondenceEdgeLenght, array_view<UINT32> execTimes);
        com_array<float> LocalRANSAC(array_view<double> transform, double correspondenceEdgeLenght, array_view<UINT32> execTimes, int roomIndex);
        float ICP(array_view<double> transform, array_view<const double> initTransform, int pcdID, double maxCorrespondenceDist, int maxIterations, array_view<UINT32> execTime);

    private:
        // Target PCD
        MultiPCD m_TargetPCD;

        // Candidate PCDs
        std::vector<MultiPCD> m_CandidatePcdList;

        // Number of downsamplings (LOD)
        UINT32 m_NumDownsamples;

        // Grid sizes
        std::vector<UINT32> m_DownsampleSizes;

        std::vector<Eigen::Vector3d> ReducePoints(PCD& points, uint32_t maxPoints);
        void DownsamplePCD(MultiPCD& pcds);
        void ComputeFPFH(PCD& pcd);
    };
}

namespace winrt::BIM2XRUnityPlugin::factory_implementation
{
    struct PCDRegistration : PCDRegistrationT<PCDRegistration, implementation::PCDRegistration>
    {
    };
}
