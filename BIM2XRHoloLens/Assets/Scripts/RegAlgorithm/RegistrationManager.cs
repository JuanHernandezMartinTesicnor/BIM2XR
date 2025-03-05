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

public class RegistrationManager : ScriptableObject
{
    private int regularGridSize = 100;
    private List<Vector3> _targetPCD;
    private int _selectedCandidate = -1;
    private Matrix4x4 transformMatrix;
    private int[] _regularGrid;
    private int _candidateCount = 0;
#if ENABLE_WINMD_SUPPORT
    private PCDRegistration pcdRegistration;
#endif

    public void Init()
    {
        _targetPCD = new List<Vector3>();
        _regularGrid = new int[regularGridSize * regularGridSize * regularGridSize];
        for (int i = 0; i < _regularGrid.Length; i++)
            _regularGrid[i] = -1;

#if ENABLE_WINMD_SUPPORT
        pcdRegistration = new PCDRegistration();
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

    #endregion

    public Vector3[] AppendToTarget(ref Vector3[] points)
    {
        Debug.Log("Cleaning a " + _targetPCD.Count + " point cloud");

        List<Vector3> cleanPoints = new List<Vector3>();

        int x, y, z;
        int cleanPointsCount = 0;
        for (int i = 0; i < points.Length; i++)
        {
            x = (int)(points[i].x * 10) + (regularGridSize / 2);
            y = (int)(points[i].y * 10) + (regularGridSize / 2);
            z = (int)(points[i].z * 10) + (regularGridSize / 2);

            int index = x * regularGridSize * regularGridSize + y * regularGridSize + z;
            if (_regularGrid[index] == -1)
            {
                _regularGrid[index] = _targetPCD.Count + cleanPointsCount;
                cleanPointsCount++;
                cleanPoints.Add(points[i]);
            }
        }

        _targetPCD.AddRange(cleanPoints.ToArray());

        Debug.Log("New point cloud has " + _targetPCD.Count + " points");

        return cleanPoints.ToArray();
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

    public Matrix4x4 Registration(double voxelSize = 0.15, double correspondenceEdgeLength = 0.9)
    {
        Debug.Log("Starting registration");

        // Update target pcd in the plugin side
        UpdateTargetPCD();

        double[] transform = new double[16 * _candidateCount];
        float[] fitness;
#if ENABLE_WINMD_SUPPORT
        fitness = pcdRegistration.RANSAC(transform, voxelSize, correspondenceEdgeLength);
#else
        fitness = new float[0];
#endif
        int bestFitIndex = 0;
        float bestFit = 0.0f;

        for (int i = 0; i < fitness.Length; i++)
        {
            Debug.Log(i + " result: " + fitness[i]);
            if (fitness[i] > bestFit)
            {
                bestFit = fitness[i];
                bestFitIndex = i;
            }
        }

        _selectedCandidate = bestFitIndex;

        double[] transformICP = new double[16];
        double[] initICP = new double[16];

        for (int i = 0; i < 4; i++)
        {
            for (int j = 0; j < 4; j++)
            {
                initICP[j + i * 4] = transform[(16 * _selectedCandidate) + (4 * i + j)];
            }
        }

        // Execute ICP to improve registration result
        float fitnessICP = 0.0f;
#if ENABLE_WINMD_SUPPORT
        //fitnessICP = pcdRegistration.ICP(transformICP, initICP, _selectedCandidate, 1.0, 30);
#endif

        Matrix4x4 transformMat = new Matrix4x4();
        Matrix4x4 transformMatICP = new Matrix4x4();
        transformMatICP = Matrix4x4.identity;

        for (int i = 0; i < 4; i++)
        {
            for (int j = 0; j < 4; j++)
            {
                transformMat[j, i] = (float)initICP[j + i * 4];
                //transformMatICP[j, i] = (float)transformICP[4 * i + j];
            }
        }
        transformMatrix = transformMat * transformMatICP;

        Debug.Log("Registration done");
        Debug.Log("\n" + transformMatrix.ToString());
        Debug.Log("Fitness: " + bestFit);
        Debug.Log("Fitness ICP: " + fitnessICP);

        return transformMatrix;
    }
}
