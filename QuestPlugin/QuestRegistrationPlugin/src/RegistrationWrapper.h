#pragma once
#include <cstdint>

#ifdef __cplusplus
extern "C" {
#endif

// Opaque handle a la clase C++
typedef void* RegistrationHandle;

// Crear / destruir
RegistrationHandle CreateRegistration(const double* downsample_sizes, int downsample_count, bool extract_edges);
void DestroyRegistration(RegistrationHandle handle);

// Target / candidates: pasamos arrays de floats interleaved [x,y,z,...] y normales [nx,ny,nz,...]
void SetTargetPcd_FromFloatArrays(RegistrationHandle handle, const float* vertices, int vertex_count, const float* normals, int normal_count, double voxel_size);
void AddCandidatePcd_FromFloatArrays(RegistrationHandle handle, const float* vertices, int vertex_count, const float* normals, int normal_count, double voxel_size);

// Ejecutables: RANSAC devuelve número de transformaciones y escritura en transform_out (caller proporciona buffer)
// transform_out debe ser double[length*16] (cada transform 4x4 row-major). returns number of transforms written.
int RANSAC_Run(RegistrationHandle handle, double* transform_out, int max_transforms, double edge_threshold);

// ICP: devuelve 0=ok, >0 error, y escribe transform_out (16 doubles)
int ICP_Run(RegistrationHandle handle, double* transform_out /*out 16*/, const double* init_transform /*16*/, int pcd_id, double max_corres_dist, int max_iter, bool use_plane, float* out_rmse /*optional*/);

// Helper: liberar memoria si devuelves buffers desde C++ (opcional)
void FreeBuffer(void* buffer);

#ifdef __cplusplus
}
#endif

class RegistrationWrapper
{
};
