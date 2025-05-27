using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using System.Threading.Tasks;
using System;
using System.IO;

#if ENABLE_WINMD_SUPPORT
using BIM2XRUnityPlugin;
#endif

public class RegistrationManager
{
    public List<Matrix4x4> candidateTransforms = new List<Matrix4x4>();
    public List<int> bestFitIndexes = new List<int>();
    public int roomSelected = -1;
    // Size in meters (10.0f = 1dam, 1.0f = 1m, 0.1f = 1dm, 0.01f = 1cm,...)
    private float _regularGridSize = 0.1f;
    private List<Vector3> _targetPCD;
    private int _selectedCandidate = -1;
    private Matrix4x4 transformMatrix;
    private HashSet<UInt64> _regularGrid;
    private int _candidateCount = 0;
    private UInt32[] _downsamplingSizes = { 100, 500, 1000 };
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
        _regularGrid = new HashSet<UInt64>();
#if ENABLE_WINMD_SUPPORT
        pcdRegistration = new PCDRegistration();
        pcdRegistration.SetDownsamplingSizes(_downsamplingSizes);
#endif
    }

    #region Getters & Setters

    public Vector3[] GetTargetPCD()
    {
        return _targetPCD.ToArray();
    }

    public Vector3[] GetCandidatePCD(int index)
    {
        float[] points = new float[0];

#if ENABLE_WINMD_SUPPORT
        points = pcdRegistration.GetCandidatePCD(index);
#endif
        if (points.Length == 0)
            return new Vector3[0];

        Vector3[] candidate = new Vector3[points.Length / 3];

        for (int i = 0; i < candidate.Length; i++)
        {
            candidate[i] = new Vector3(points[i + 0], points[i + 1], points[i + 2]);
        }

        return candidate;
    }

    public int GetSelectedCandidate()
    {
        return _selectedCandidate;
    }

    public Matrix4x4 GetTransformMatrix()
    {
        return transformMatrix;
    }

    public void SetCandidate(ref Double[] points)
    {
#if ENABLE_WINMD_SUPPORT
        pcdRegistration.AddCandidatePCD(points);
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

    public UInt32[] GetDownsamplingSizes()
    {
        return _downsamplingSizes;
    }

    #endregion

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

    public Vector3[] AppendToTarget(ref Vector3[] points)
    {
        Debug.Log("Cleaning a " + _targetPCD.Count + " point cloud");

        List<Vector3> cleanPoints = new List<Vector3>();

        int cleanPointsCount = 0;
        for (int i = 0; i < points.Length; i++)
        {
            UInt64 hash = HashPoint(ref points[i], _regularGridSize);

            if (!_regularGrid.Contains(hash))
            {
                _regularGrid.Add(hash);
                cleanPointsCount++;
                cleanPoints.Add(points[i]);
            }
        }

        _targetPCD.AddRange(cleanPoints.ToArray());

        Debug.Log("New point cloud has " + _targetPCD.Count + " points");

        return cleanPoints.ToArray();
    }

    public void CleanTarget()
    {
        _targetPCD.Clear();
        _regularGrid.Clear();
    }

    private void UpdateTargetPCD()
    {
        double[] pluginPoints = new double[_targetPCD.Count * 3];

        for (int i = 0; i < _targetPCD.Count; i++)
        {
            pluginPoints[3 * i + 0] = _targetPCD[i].x;
            pluginPoints[3 * i + 1] = _targetPCD[i].y;
            pluginPoints[3 * i + 2] = _targetPCD[i].z;
        }

#if ENABLE_WINMD_SUPPORT
        pcdRegistration.SetTargetPCD(pluginPoints);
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




    private void PrepareForIcp(double[] transform, double[] transformICP, ref double[] initICP, int candidateIndex = -1)
    {
        if (candidateIndex == -1)
        {
            candidateIndex = _selectedCandidate;
        }

        for (int i = 0; i < 4; i++)
        {
            for (int j = 0; j < 4; j++)
            {
                initICP[4 * i + j] = transform[(16 * candidateIndex) + (4 * i + j)];
            }
        }

        // Execute ICP to improve registration result
        _ICPExecTime = new UInt32[1];

#if ENABLE_WINMD_SUPPORT
        _ICPFitness = pcdRegistration.ICP(transformICP, initICP, candidateIndex, 0.5, 30, _ICPExecTime);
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

    private List<int> FindBestFitnessGroup()
    {
        List<int> bestFitIndexes = new List<int>();
        float bestFitValue = 0.0f;
        float fitnesTolerance = 0.01f;

        for (int i = 0; i < _fitnessRes.Length; i++)
        {
            Debug.Log(i + " result: " + _fitnessRes[i]);

            if (_fitnessRes[i] > bestFitValue - fitnesTolerance && _fitnessRes[i] < bestFitValue + fitnesTolerance)
            {
                bestFitIndexes.Add(i);
            }

            if (_fitnessRes[i] > bestFitValue + fitnesTolerance)
            {
                bestFitValue = _fitnessRes[i];
                bestFitIndexes.Clear();
                bestFitIndexes.Add(i);
            }
        }

        return bestFitIndexes;
    }


    private Matrix4x4 BuildFinalMatrix(double[] initICP, double[] transformICP, System.Diagnostics.Stopwatch regWatch)
    {
        Matrix4x4 transformMat = new Matrix4x4();
        Matrix4x4 transformMatICP = Matrix4x4.identity;

        for (int i = 0; i < 4; i++)
        {
            for (int j = 0; j < 4; j++)
            {
                transformMat[j, i] = (float)initICP[4 * i + j];
                transformMatICP[j, i] = (float)transformICP[4 * i + j];
            }
        }
        transformMatrix = transformMatICP;

        regWatch.Stop();
        _RegistrationTime = (UInt32)regWatch.ElapsedMilliseconds;

        return transformMatrix;
    }



    public Matrix4x4 LocalRegistration(double voxelSize = 0.15, double correspondenceEdgeLength = 0.9, float maxRotationAngle = 20.0f)
    {
        var regWatch = System.Diagnostics.Stopwatch.StartNew();
        // Update target pcd in the plugin side
        UpdateTargetPCD();
        double[] transform = new double[16 * _candidateCount];
        _RANSACExecTimes = new UInt32[_candidateCount * _downsamplingSizes.Length];

#if ENABLE_WINMD_SUPPORT
        _fitnessRes = pcdRegistration.LocalRANSAC(transform, correspondenceEdgeLength, _RANSACExecTimes, roomSelected);
#else
        return Matrix4x4.identity;
#endif

        _selectedCandidate = FindBestFitness();
        roomSelected = _selectedCandidate;
        double[] transformICP = new double[16];
        double[] initICP = new double[16];
        PrepareForIcp(transform, transformICP, ref initICP);
        return BuildFinalMatrix(initICP, transformICP, regWatch);
    }




    public Matrix4x4 FullRegistration(double voxelSize = 0.15, double correspondenceEdgeLength = 0.9, float maxRotationAngle = 20.0f)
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

        _selectedCandidate = FindBestFitness();
        roomSelected = _selectedCandidate;

        bestFitIndexes = FindBestFitnessGroup();
        candidateTransforms = new List<Matrix4x4>();

        for (int i = 0; i < bestFitIndexes.Count; i++)
        {
            double[] transformICP = new double[16];
            double[] initICP = new double[16];
            PrepareForIcp(transform, transformICP, ref initICP, bestFitIndexes[i]);

            candidateTransforms.Add(BuildFinalMatrix(initICP, transformICP, regWatch));
        }

        return candidateTransforms[0];
    }
}
