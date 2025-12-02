using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;

public class RegistrationManager : MonoBehaviour
{
    public int roomSelected = -1;

    // Grid and downsampling
    private float _regularGridSize = 0.075f;
    private double[] _downsamplingSizes = { 0.3, 0.15 };

    // Target cloud kept locally (to build SetTarget call)
    private List<Vector3> _targetPCD;
    private List<Vector3> _targetNormals;
    private HashSet<UInt64> _regularGrid;

    // Candidates storage (kept locally so GetCandidatePCD works similarly al antiguo)
    private List<float[]> _candidatesVertices = new List<float[]>();
    private List<float[]> _candidatesNormals = new List<float[]>();
    private int _candidateCount = 0;

    // Results / metrics (some left as placeholders por limitaciones del wrapper)
    private double[] _lastRansacTransforms = null; // n * 16 doubles
    private float[] _fitnessRes = new float[0];
    private float _ICPFitness = 0.0f;
    private UInt32[] _RANSACExecTimes = new UInt32[0]; 
    private UInt32[] _ICPExecTime = new UInt32[0];
    private UInt32 _RegistrationTime = 0;

    // Internal plugin handle
    private System.IntPtr _handle = System.IntPtr.Zero;

    public void Init()
    {
        _targetPCD = new List<Vector3>();
        _targetNormals = new List<Vector3>();
        _regularGrid = new HashSet<UInt64>();

        // create plugin registration instance
        //_handle = PluginWrapper.CreateRegistration(_downsamplingSizes, _downsamplingSizes.Length, false);
    }

    public void Dispose()
    {
        if (_handle != System.IntPtr.Zero)
        {
            PluginWrapper.DestroyRegistration(_handle);
            _handle = System.IntPtr.Zero;
        }
    }

    #region Getters & Setters (compatibles con tu API antigua)

    public void SetDownsamplingSize(double size)
    {
        _downsamplingSizes = new double[] { size };
        // El wrapper actual no expone un setter separado; si lo añadieras, aquí hay que llamarlo.
    }

    public void GetTargetPCD(out Vector3[] outPoints, out Vector3[] outNormals)
    {
        outPoints = _targetPCD.ToArray();
        outNormals = _targetNormals.ToArray();
    }

    public UInt32 GetTargetSize()
    {
        return (UInt32)_targetPCD.Count;
    }

    public void GetCandidatePCD(int index, out Vector3[] outPoints, out Vector3[] outNormals)
    {
        if (index < 0 || index >= _candidateCount)
        {
            outPoints = new Vector3[0];
            outNormals = new Vector3[0];
            return;
        }

        float[] v = _candidatesVertices[index];
        float[] n = _candidatesNormals[index];
        int num = v.Length / 3;
        outPoints = new Vector3[num];
        outNormals = new Vector3[num];
        for (int i = 0; i < num; i++)
        {
            outPoints[i] = new Vector3(v[i * 3 + 0], v[i * 3 + 1], v[i * 3 + 2]);
            outNormals[i] = new Vector3(n[i * 3 + 0], n[i * 3 + 1], n[i * 3 + 2]);
        }
    }

    public UInt32 GetCandidateSize(int index)
    {
        if (index < 0 || index >= _candidateCount) return 0;
        return (UInt32)(_candidatesVertices[index].Length / 3);
    }

    public int GetSelectedCandidate()
    {
        return roomSelected;
    }

    public Matrix4x4 GetTransformMatrix()
    {
        // No guard: devolver identidad si no se ha calculado
        return Matrix4x4.identity;
    }

    public void SetCandidate(ref Double[] points, ref Double[] normals)
    {
        // Invert nz like the old code
        for (int i = 2; i < normals.Length; i += 3)
        {
            normals[i] = -normals[i];
        }

        // Convert to float arrays (plugin expects floats)
        float[] fv = new float[points.Length];
        float[] fn = new float[normals.Length];
        for (int i = 0; i < points.Length; i++) fv[i] = (float)points[i];
        for (int i = 0; i < normals.Length; i++) fn[i] = (float)normals[i];

        // Store locally so GetCandidatePCD can return values
        _candidatesVertices.Add(fv);
        _candidatesNormals.Add(fn);
        _candidateCount++;

        // Add to plugin side as candidate
        // Asumimos voxel default, puedes parametrizarlo si quieres
        double voxel_size = 0.02;
        PluginWrapper.AddCandidatePcd_FromFloatArrays(_handle, fv, fv.Length / 3, fn, fn.Length / 3, voxel_size);
    }

    public int GetCandidateCount()
    {
        return _candidateCount;
    }

    public UInt32[] GetRANSACExecTimes()
    {
        return _RANSACExecTimes;
    }

    public UInt32 GetICPExecTime()
    {
        return _ICPExecTime != null && _ICPExecTime.Length > 0 ? _ICPExecTime[0] : 0;
    }

    public UInt32 GetRegistrationTime()
    {
        return _RegistrationTime;
    }

    public float[] GetFitnessResults()
    {
        return _fitnessRes;
    }

    public float GetICPFitness()
    {
        return _ICPFitness;
    }

    public float GetGridSize()
    {
        return _regularGridSize;
    }

    public double[] GetDownsamplingSizes()
    {
        return _downsamplingSizes;
    }

    #endregion

    #region Hashing / AppendToTarget (igual que antes)

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static ulong ZigZag(long v)
    {
        return (ulong)((v << 1) ^ (v >> 63));
    }

    private ulong HashPoint(ref Vector3 point, float precision)
    {
        double inv = 1.0 / (double)precision;
        const double eps = 1e-9;

        long ix = (long)Math.Floor(((double)point.x) * inv + eps);
        long iy = (long)Math.Floor(((double)point.y) * inv + eps);
        long iz = (long)Math.Floor(((double)point.z) * inv + eps);

        // Robust mix: inspired by xxhash
        const ulong P1 = 11400714819323198485UL;
        const ulong P2 = 14029467366897019727UL;
        const ulong P3 = 1609587929392839161UL;
        const ulong SEED = 0x9E3779B97F4A7C15UL;    // 64-bit golden ratio

        ulong h = SEED;
        h ^= ZigZag(ix) * P1; h = (h << 31) | (h >> 33); h *= P2;
        h ^= ZigZag(iy) * P2; h = (h << 31) | (h >> 33); h *= P3;
        h ^= ZigZag(iz) * P3; h = (h << 31) | (h >> 33); h *= P1;

        return h;
    }

    public Vector3[] AppendToTarget(ref Vector3[] points, ref Vector3[] normals)
    {
        List<Vector3> cleanPoints = new List<Vector3>();
        List<Vector3> cleanNormals = new List<Vector3>();

        for (int i = 0; i < points.Length; i++)
        {
            UInt64 hash = HashPoint(ref points[i], _regularGridSize);
            if (!_regularGrid.Contains(hash))
            {
                _regularGrid.Add(hash);
                cleanPoints.Add(points[i]);
                cleanNormals.Add(normals[i]);
            }
        }

        Vector3[] cleanPointsArray = cleanPoints.ToArray();
        _targetPCD.AddRange(cleanPointsArray);
        _targetNormals.AddRange(cleanNormals.ToArray());

        return cleanPointsArray;
    }

    public void CleanTarget()
    {
        _targetPCD.Clear();
        _targetNormals.Clear();
        _regularGrid.Clear();
    }

    #endregion

    #region Plugin update / Registration pipeline

    private void UpdateTargetPCD()
    {
        // Build double arrays from _targetPCD (plugin Create/SetTarget wants float in wrapper; use float)
        if (_targetPCD.Count == 0) return;

        float[] pluginPoints = new float[_targetPCD.Count * 3];
        float[] pluginNormals = new float[_targetNormals.Count * 3];

        for (int i = 0; i < _targetPCD.Count; i++)
        {
            pluginPoints[3 * i + 0] = _targetPCD[i].x;
            pluginPoints[3 * i + 1] = _targetPCD[i].y;
            pluginPoints[3 * i + 2] = _targetPCD[i].z;

            pluginNormals[3 * i + 0] = _targetNormals[i].x;
            pluginNormals[3 * i + 1] = _targetNormals[i].y;
            pluginNormals[3 * i + 2] = _targetNormals[i].z;
        }

        // Call plugin SetTargetPcd (voxel param as default)
        double voxel = 0.02;
        PluginWrapper.SetTargetPcd_FromFloatArrays(_handle, pluginPoints, pluginPoints.Length / 3, pluginNormals, pluginNormals.Length / 3, voxel);
    }

    public Matrix4x4 Registration(double voxelSize = 0.15, double correspondenceEdgeLength = 0.9, float maxRotationAngle = 20.0f)
    {
        var regWatch = System.Diagnostics.Stopwatch.StartNew();

        // 1) push target to plugin
        UpdateTargetPCD();

        // 2) RANSAC: request up to candidateCount transforms (cap to something sensible)
        int maxTransforms = Math.Max(1, _candidateCount);
        double[] ransac_out = new double[16 * maxTransforms];

        // RANSAC_Run returns number of transforms found (per wrapper). Edge threshold set using correspondenceEdgeLength.
        int found = PluginWrapper.RANSAC_Run(_handle, ransac_out, maxTransforms, correspondenceEdgeLength);

        _lastRansacTransforms = ransac_out;
        // Note: wrapper does not return fitness array in signature; so we can't fill _fitnessRes like before.
        // Keep an array of zeros with candidateCount length to preserve API shape.
        _fitnessRes = new float[_candidateCount];
        for (int i = 0; i < _fitnessRes.Length; i++) _fitnessRes[i] = 0f;

        // Select best candidate by heuristic: if nothing returned, pick 0
        int selected = 0;
        if (found <= 0)
        {
            selected = 0;
        }
        else
        {
            // The wrapper gives transforms in ransac_out sequentially; without fitness we pick the first as default.
            selected = 0;
        }
        roomSelected = selected;

        // 3) Prepare initICP from RANSAC result (if any)
        double[] initICP = new double[16];
        if (found > selected)
        {
            Array.Copy(ransac_out, selected * 16, initICP, 0, 16);
        }
        else
        {
            // identity
            for (int i = 0; i < 16; i++) initICP[i] = (i % 5 == 0 ? 1.0 : 0.0);
        }

        // 4) Exec ICP (multiple passes like old code with decreasing distance & increasing iterations)
        double[] transformICP = new double[16];
        float[] out_rmse = new float[1];

        // First pass
        PluginWrapper.ICP_Run(_handle, transformICP, initICP, selected, 3.0 * (double)_regularGridSize, 20, true, out_rmse);
        Array.Copy(transformICP, initICP, 16);

        // Second pass
        PluginWrapper.ICP_Run(_handle, transformICP, initICP, selected, 2.0 * (double)_regularGridSize, 40, true, out_rmse);
        Array.Copy(transformICP, initICP, 16);

        // Third pass (final)
        PluginWrapper.ICP_Run(_handle, transformICP, initICP, selected, 1.2 * (double)_regularGridSize, 100, true, out_rmse);
        Array.Copy(transformICP, initICP, 16);

        regWatch.Stop();
        _RegistrationTime = (UInt32)regWatch.ElapsedMilliseconds;

        // Convert final initICP (which contains the last transform) to Matrix4x4 and return
        Matrix4x4 finalMat = BuildFinalMatrix(initICP);
        return finalMat;
    }

    private Matrix4x4 BuildFinalMatrix(double[] transformICP)
    {
        // The old code used transformICP[4*i + j] and then assigned transformMat[j,i] = (float)transformICP[4*i + j]
        Matrix4x4 transformMatICP = Matrix4x4.identity;
        for (int i = 0; i < 4; i++)
        {
            for (int j = 0; j < 4; j++)
            {
                transformMatICP[j, i] = (float)transformICP[4 * i + j];
            }
        }
        return transformMatICP;
    }

    #endregion
}
