#include "RegistrationWrapper.h"
#include "Registration.h" // tu header original (primera versión)
#include <vector>
#include <cstring>
#include <cstdlib>

extern "C" {

// Crear (convierte array C double -> std::vector<double>)
RegistrationHandle CreateRegistration(const double* downsample_sizes, int downsample_count, bool extract_edges)
{
    std::vector<double> sizes;
    if (downsample_sizes && downsample_count > 0) {
        sizes.assign(downsample_sizes, downsample_sizes + downsample_count);
    }
    Registration* reg = new Registration(sizes, extract_edges);
    return static_cast<RegistrationHandle>(reg);
}

void DestroyRegistration(RegistrationHandle handle)
{
    if (!handle) return;
    Registration* reg = static_cast<Registration*>(handle);
    delete reg;
}

// Helper interno: convierte arrays float->PointCloud (suponiendo tu API acepta shared_ptr<open3d::geometry::PointCloud>)
static std::shared_ptr<open3d::geometry::PointCloud> CreatePointCloudFromFloatArrays(const float* vertices, int vertex_count, const float* normals, int normal_count)
{
    auto pcd = std::make_shared<open3d::geometry::PointCloud>();
    if (vertices && vertex_count > 0) {
        pcd->points_.resize(vertex_count);
        for (int i = 0; i < vertex_count; ++i) {
            pcd->points_[i] = Eigen::Vector3d(
                static_cast<double>(vertices[3*i + 0]),
                static_cast<double>(vertices[3*i + 1]),
                static_cast<double>(vertices[3*i + 2]));
        }
    }
    if (normals && normal_count > 0) {
        pcd->normals_.resize(normal_count);
        for (int i = 0; i < normal_count; ++i) {
            pcd->normals_[i] = Eigen::Vector3d(
                static_cast<double>(normals[3*i + 0]),
                static_cast<double>(normals[3*i + 1]),
                static_cast<double>(normals[3*i + 2]));
        }
    }
    return pcd;
}

void SetTargetPcd_FromFloatArrays(RegistrationHandle handle, const float* vertices, int vertex_count, const float* normals, int normal_count, double voxel_size)
{
    if (!handle) return;
    Registration* reg = static_cast<Registration*>(handle);

    auto pcd = CreatePointCloudFromFloatArrays(vertices, vertex_count, normals, normal_count);
    reg->SetTargetPcd(pcd, voxel_size);
}

void AddCandidatePcd_FromFloatArrays(RegistrationHandle handle, const float* vertices, int vertex_count, const float* normals, int normal_count, double voxel_size)
{
    if (!handle) return;
    Registration* reg = static_cast<Registration*>(handle);

    // Creamos un solo elemento en el vector, como espera SetCandidatePcds
    auto pcd = CreatePointCloudFromFloatArrays(vertices, vertex_count, normals, normal_count);
    std::vector<std::shared_ptr<open3d::geometry::PointCloud>> candidates;
    candidates.push_back(pcd);

    reg->SetCandidatePcds(candidates, voxel_size);
}

// RANSAC: recibe un buffer double[] con tamaño max_transforms*16
int RANSAC_Run(RegistrationHandle handle, double* transform_out, int max_transforms, double edge_threshold)
{
    if (!handle || !transform_out || max_transforms <= 0) return 0;
    Registration* reg = static_cast<Registration*>(handle);

    std::vector<Eigen::Matrix4d> transforms;
    auto results = reg->RANSAC(transforms, edge_threshold);

    int written = 0;
    for (size_t i = 0; i < transforms.size() && written < max_transforms; ++i) {
        const Eigen::Matrix4d& m = transforms[i];
        // copiar row-major 4x4
        for (int r = 0; r < 4; ++r)
            for (int c = 0; c < 4; ++c)
                transform_out[written*16 + r*4 + c] = m(r,c);
        ++written;
    }
    return written;
}

// ICP: escribir transform de salida (16 doubles)
int ICP_Run(RegistrationHandle handle, double* transform_out, const double* init_transform, int pcd_id, double max_corres_dist, int max_iter, bool use_plane, float* out_rmse)
{
    if (!handle || !transform_out) return 1;
    Registration* reg = static_cast<Registration*>(handle);

    Eigen::Matrix4d out;
    Eigen::Matrix4d init = Eigen::Matrix4d::Identity();
    if (init_transform) {
        for (int r=0;r<4;++r) for (int c=0;c<4;++c) init(r,c) = init_transform[r*4 + c];
    }

    RegistrationResult res = reg->ICP(out, init, pcd_id, max_corres_dist, max_iter, use_plane);

    // Copiar a transform_out
    for (int r=0;r<4;++r)
        for (int c=0;c<4;++c)
            transform_out[r*4 + c] = out(r,c);

    if (out_rmse) *out_rmse = static_cast<float>(res.rmse);

    return 0; // OK
}

void FreeBuffer(void* buffer)
{
    if (buffer) std::free(buffer);
}

} // extern "C"
