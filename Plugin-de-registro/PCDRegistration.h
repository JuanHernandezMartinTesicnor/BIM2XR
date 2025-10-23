#pragma once

#include "PCDRegistration.g.h"

#include "Eigen/core"
#include "open3d/geometry/PointCloud.h"
#include "open3d/pipelines/registration/Feature.h"

namespace winrt::BIM2XRUnityPlugin::implementation
{
    struct StructuralDescriptor
    {
        Eigen::Vector3d aspectRatio;
        std::vector<float> distanceHistogram;
    };

    struct PCD
    {
        open3d::geometry::PointCloud pcd;
        std::shared_ptr<open3d::pipelines::registration::Feature> fpfh;
        double estimatedSpacing;
        StructuralDescriptor desc;

        PCD()
        {
            pcd = open3d::geometry::PointCloud();
            fpfh = std::make_shared<open3d::pipelines::registration::Feature>();
            estimatedSpacing = 0.0;
            desc = {};
        }
    };
    typedef std::vector<PCD> MultiPCD;

    struct PCDRegistration : PCDRegistrationT<PCDRegistration>
    {
        PCDRegistration() = default;

        void SetBaseSize(double sampleSize);
        void SetDownsamplingSizes(array_view<const double> downsampleSizes);
        void SetTargetPCD(array_view<const double> vertices, array_view<const double> normals);
        void GetTargetPCD(com_array<float>& vertices, com_array<float>& normals);
        UINT32 GetTargetSize();
        void AddCandidatePCD(array_view<const double> vertices, array_view<const double> normals);
        void RecalculateDownsample();
        void GetCandidatePCD(int index, com_array<float>& vertices, com_array<float>& normals);
        UINT32 GetCandidateSize(int index);
        com_array<float> RANSAC(array_view<double> transform, double correspondenceEdgeLenght, array_view<UINT32> execTimes);
        com_array<float> LocalRANSAC(array_view<double> transform, double correspondenceEdgeLenght, array_view<UINT32> execTimes, int roomIndex);
        float ICP_Point(array_view<double> transform, array_view<const double> initTransform, int pcdID, double maxCorrespondenceDist, int maxIterations, array_view<UINT32> execTime);
        float ICP_Plane(array_view<double> transform, array_view<const double> initTransform, int pcdID, double maxCorrespondenceDist, int maxIterations, array_view<UINT32> execTime);

    private:
        // Target PCD
        MultiPCD m_TargetPCD;

        // Candidate PCDs
        std::vector<MultiPCD> m_CandidatePcdList;

        // Number of downsamplings (LOD)
        UINT32 m_NumDownsamples;

        // Grid sizes
        double m_BaseSize;
        std::vector<double> m_DownsampleSizes;

        void ExtractEdges(PCD& pcd);
        PCD ReducePoints(const PCD& points, double precision);
        void DownsamplePCD(MultiPCD& pcds);
        void ComputeNormals(PCD& pcd);
        void ComputeFPFH(PCD& pcd);
        void ComputeDescriptor(PCD& pcd, size_t numSamples, size_t histBins);
        float CompareDescriptors(PCD& pcd1, PCD& pcd2);
    };
}

namespace winrt::BIM2XRUnityPlugin::factory_implementation
{
    struct PCDRegistration : PCDRegistrationT<PCDRegistration, implementation::PCDRegistration>
    {
    };
}
