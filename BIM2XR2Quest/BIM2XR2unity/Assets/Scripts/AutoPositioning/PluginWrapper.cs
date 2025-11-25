using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

public class PluginWrapper
{
    const string LIB_NAME = "questRegistrationPlugin";

    [DllImport(LIB_NAME)]
    private static extern IntPtr CreateRegistration([In] double[] downsample_sizes, int downsample_count, bool extract_edges);

    [DllImport(LIB_NAME)]
    private static extern void DestroyRegistration(IntPtr handle);

    [DllImport(LIB_NAME)]
    private static extern void SetTargetPcd_FromFloatArrays(IntPtr handle,
        [In] float[] vertices, int vertex_count,
        [In] float[] normals, int normal_count,
        double voxel_size);

    [DllImport(LIB_NAME)]
    private static extern void AddCandidatePcd_FromFloatArrays(IntPtr handle,
        [In] float[] vertices, int vertex_count,
        [In] float[] normals, int normal_count,
        double voxel_size);

    [DllImport(LIB_NAME)]
    private static extern int RANSAC_Run(IntPtr handle,
        [Out] double[] transform_out, int max_transforms,
        double edge_threshold);

    [DllImport(LIB_NAME)]
    private static extern int ICP_Run(IntPtr handle,
        [Out] double[] transform_out,  // output 16 doubles
        [In] double[] init_transform,  // input 16 doubles
        int pcd_id,
        double max_corres_dist,
        int max_iter,
        [MarshalAs(UnmanagedType.I1)] bool use_plane,
        [Out] float[] out_rmse); // optional, puede ser null

    [DllImport(LIB_NAME)]
    private static extern void FreeBuffer(IntPtr buffer);

    

}