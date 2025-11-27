using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using System.Threading.Tasks;
using System;
using System.IO;
using System.Runtime.CompilerServices;

#if ENABLE_WINMD_SUPPORT
using BIM2XRUnityPlugin;
#endif

public class RegistrationManager
{
    public int roomSelected = -1;
    // Size in meters (10.0f = 1dam, 1.0f = 1m, 0.1f = 1dm, 0.01f = 1cm,...)
    private float _regularGridSize = 0.075f;
    private List<Vector3> _targetPCD;
    private List<Vector3> _targetNormals;
    private int _selectedCandidate = -1;
    private Matrix4x4 _transformMatrix;
    private HashSet<UInt64> _regularGrid;
    private int _candidateCount = 0;
    private double[] _downsamplingSizes = { 0.3, 0.15 };
    private UInt32[] _RANSACExecTimes;
    private UInt32[] _ICPExecTime;
    private UInt32 _RegistrationTime = 0;
    private float[] _fitnessRes;
    private float _ICPFitness = 0.0f;
#if ENABLE_WINMD_SUPPORT
    private PCDRegistration pcdRegistration;
#endif

    public void Init()
    {
        _targetPCD = new List<Vector3>();
        _targetNormals = new List<Vector3>();
        _regularGrid = new HashSet<UInt64>();
#if ENABLE_WINMD_SUPPORT
        pcdRegistration = new PCDRegistration();
        pcdRegistration.SetBaseSize(_regularGridSize);
        pcdRegistration.SetDownsamplingSizes(_downsamplingSizes);
#endif
    }

    #region Getters & Setters

    public void SetDownsamplingSize(double size)
    {
#if ENABLE_WINMD_SUPPORT
        _downsamplingSizes = new double[] { size };
        pcdRegistration.SetDownsamplingSizes(_downsamplingSizes);
        pcdRegistration.RecalculateDownsample();
#endif
    }

    public void GetTargetPCD(out Vector3[] outPoints, out Vector3[] outNormals)
    {
        float[] points = new float[0];
        float[] normals = new float[0];

#if ENABLE_WINMD_SUPPORT
        pcdRegistration.GetTargetPCD(out points, out normals);
#endif
        if (points.Length == 0 || normals.Length == 0)
        {
            outPoints = new Vector3[0];
            outNormals = new Vector3[0];
            return;
        }

        int numPoints = points.Length / 3;
        outPoints = new Vector3[numPoints];
        outNormals = new Vector3[numPoints];

        for (int i = 0; i < numPoints; i++)
        {
            outPoints[i] = new Vector3(points[3 * i + 0], points[3 * i + 1], points[3 * i + 2]);
            outNormals[i] = new Vector3(normals[3 * i + 0], normals[3 * i + 1], normals[3 * i + 2]);
        }
    }

    public UInt32 GetTargetSize()
    {
#if ENABLE_WINMD_SUPPORT
        return pcdRegistration.GetTargetSize();
#else
        return 0;
#endif
    }

    public void GetCandidatePCD(int index, out Vector3[] outPoints, out Vector3[] outNormals)
    {
        float[] points = new float[0];
        float[] normals = new float[0];

#if ENABLE_WINMD_SUPPORT
        pcdRegistration.GetCandidatePCD(index, out points, out normals);
#endif
        if (points.Length == 0 || normals.Length == 0)
        {
            outPoints = new Vector3[0];
            outNormals = new Vector3[0];
            return;
        }

        int numPoints = points.Length / 3;
        outPoints = new Vector3[numPoints];
        outNormals = new Vector3[numPoints];

        for (int i = 0; i < numPoints; i++)
        {
            outPoints[i] = new Vector3(points[3 * i + 0], points[3 * i + 1], points[3 * i + 2]);
            outNormals[i] = new Vector3(normals[3 * i + 0], normals[3 * i + 1], normals[3 * i + 2]);
        }
    }
    public UInt32 GetCandidateSize(int index)
    {
#if ENABLE_WINMD_SUPPORT
        return pcdRegistration.GetCandidateSize(index);
#else
        return 0;
#endif
    }

    public int GetSelectedCandidate()
    {
        return _selectedCandidate;
    }

    public Matrix4x4 GetTransformMatrix()
    {
        return _transformMatrix;
    }

    public void SetCandidate(ref Double[] points, ref Double[] normals)
    {
        // Invert nz
        for (int i = 2; i < normals.Length; i += 3)
        {
            normals[i] = -normals[i];
        }
#if ENABLE_WINMD_SUPPORT
        pcdRegistration.AddCandidatePCD(points, normals);
        _candidateCount++;
#endif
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
        return _ICPExecTime[0];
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

        ulong ZigZag(long v) => (ulong)((v << 1) ^ (v >> 63));

        ulong h = SEED;
        h ^= ZigZag(ix) * P1; h = (h << 31) | (h >> 33); h *= P2;
        h ^= ZigZag(iy) * P2; h = (h << 31) | (h >> 33); h *= P3;
        h ^= ZigZag(iz) * P3; h = (h << 31) | (h >> 33); h *= P1;

        return h;
    }
    /*
    private UInt64 HashPoint(ref Vector3 point, float precision)
    {
        UInt64 hash = 0;
        float aux;

        unsafe
        {
            aux = Mathf.Round(point.x / precision) * precision;
            UInt64 x = (UInt64)(*((UInt32*)&aux));
            aux = Mathf.Round(point.y / precision) * precision;
            UInt64 y = (UInt64)(*((UInt32*)&aux));
            aux = Mathf.Round(point.z / precision) * precision;
            UInt64 z = (UInt64)(*((UInt32*)&aux));

            hash = x ^ (y << 1) ^ (z << 2);
        }

        return hash;
    }
    */
    public Vector3[] AppendToTarget(ref Vector3[] points, ref Vector3[] normals)
    {
        Debug.Log("Cleaning a " + _targetPCD.Count + " point cloud");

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

        Debug.Log("New point cloud has " + _targetPCD.Count + " points");

        return cleanPointsArray;
    }

    public void CleanTarget()
    {
        _targetPCD.Clear();
        _targetNormals.Clear();
        _regularGrid.Clear();
    }

    private void UpdateTargetPCD()
    {
        double[] pluginPoints = new double[_targetPCD.Count * 3];
        double[] pluginNormals = new double[_targetNormals.Count * 3];

        for (int i = 0; i < _targetPCD.Count; i++)
        {
            pluginPoints[3 * i + 0] = _targetPCD[i].x;
            pluginPoints[3 * i + 1] = _targetPCD[i].y;
            pluginPoints[3 * i + 2] = _targetPCD[i].z;

            pluginNormals[3 * i + 0] = _targetNormals[i].x;
            pluginNormals[3 * i + 1] = _targetNormals[i].y;
            pluginNormals[3 * i + 2] = _targetNormals[i].z;
        }

#if ENABLE_WINMD_SUPPORT
        pcdRegistration.SetTargetPCD(pluginPoints, pluginNormals);
#endif
    }

    // Esto debe controlarlo otro script
    /*
    private void UpdateCandidateTransforms(ref Matrix4x4 transform)
    {
        for (int i = 0; i < _candidateMeshes.Count; i++)
        {
            _candidateMeshes[i].transform.position = transform.MultiplyPoint(_candidateInitPos[i]);
            _candidateMeshes[i].transform.rotation = transform.rotation * _candidateInitRot[i];
            _candidateMeshes[i].SetActive(true);
        }
    }
    */

    public Matrix4x4 Registration(double voxelSize = 0.15, double correspondenceEdgeLength = 0.9, float maxRotationAngle = 20.0f)
    {
        var regWatch = System.Diagnostics.Stopwatch.StartNew();

        // Update target pcd in the plugin side
        UpdateTargetPCD();

        double[] transform = new double[16 * _candidateCount];
        _RANSACExecTimes = new UInt32[_candidateCount * _downsamplingSizes.Length];

#if ENABLE_WINMD_SUPPORT
        _fitnessRes = pcdRegistration.RANSAC(transform, correspondenceEdgeLength, _RANSACExecTimes);    
        
#else
        return Matrix4x4.identity;
#endif

        //FilterRotatedResults(transform, maxRotationAngle);
        _selectedCandidate = FindBestFitness();
        roomSelected = _selectedCandidate;

        double[] transformICP = new double[16];
        double[] initICP = new double[16];
        ExecICP(transform, transformICP, initICP);
        regWatch.Stop();
        _RegistrationTime = (UInt32)regWatch.ElapsedMilliseconds;
        return BuildFinalMatrix(initICP);
    }


    private void ExecICP(double[] transform, double[] transformICP, double[] initICP)
    {
        for (int i = 0; i < 4; i++)
        {
            for (int j = 0; j < 4; j++)
            {
                initICP[4 * i + j] = transform[(16 * _selectedCandidate) + (4 * i + j)];
            }
        }

        // Execute ICP to improve registration result
        _ICPExecTime = new UInt32[1];
        UInt32 execTime = 0;

#if ENABLE_WINMD_SUPPORT
        _ICPFitness = pcdRegistration.ICP_Plane(transformICP, initICP, _selectedCandidate, 3.0 * (double)_regularGridSize, 20, _ICPExecTime);
        transformICP.CopyTo(initICP, 0);
        execTime += _ICPExecTime[0];
        _ICPFitness = pcdRegistration.ICP_Plane(transformICP, initICP, _selectedCandidate, 2.0 * (double)_regularGridSize, 40, _ICPExecTime);
        transformICP.CopyTo(initICP, 0);
        execTime += _ICPExecTime[0];
        _ICPFitness = pcdRegistration.ICP_Plane(transformICP, initICP, _selectedCandidate, 1.2 * (double)_regularGridSize, 60, _ICPExecTime);
        transformICP.CopyTo(initICP, 0);
        execTime += _ICPExecTime[0];
        _ICPFitness = pcdRegistration.ICP_Plane(transformICP, initICP, _selectedCandidate, 0.5 * (double)_regularGridSize, 80, _ICPExecTime);
        _ICPExecTime[0] += execTime;
#endif
    }



    private void FilterRotatedResults(double[] transform, float maxRotation)
    {
        for (int i = 0; i < _candidateCount; i++)
        {
            // Build matrix for this candidate
            Matrix4x4 ransacMat = Matrix4x4.identity;
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    ransacMat[c, r] = (float)transform[i * 16 + r * 4 + c];
                }
            }

            // Extract rotation quaternion
            Vector3 euler = ransacMat.rotation.eulerAngles;

            // Normalize from [0,360) to [-180,180)
            float rotX = euler.x > 180f ? euler.x - 360f : euler.x;
            float rotZ = euler.z > 180f ? euler.z - 360f : euler.z;

            // Compute rotation angle
            if (Mathf.Abs(rotX) > maxRotation || Mathf.Abs(rotZ) > maxRotation)
            {
                _fitnessRes[i] = 0f;
            }
        }
    }


    private int FindBestFitness()
    {
        int bestFitIndex = 0;
        float bestFit = 0.0f;

        for (int i = 0; i < _fitnessRes.Length; i++)
        {
            Debug.Log(i + " result: " + _fitnessRes[i]);
            if (_fitnessRes[i] > bestFit)
            {
                bestFit = _fitnessRes[i];
                bestFitIndex = i;
            }
        }
        return bestFitIndex;
    }


    private Matrix4x4 BuildFinalMatrix( double[] transformICP)
    {
        Matrix4x4 transformMatICP = Matrix4x4.identity;

        for (int i = 0; i < 4; i++)
        {
            for (int j = 0; j < 4; j++)
            {
                transformMatICP[j, i] = (float)transformICP[4 * i + j];
            }
        }
        _transformMatrix = transformMatICP;

        return _transformMatrix;
    }
}
