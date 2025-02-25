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

public class RegManagerTest : MonoBehaviour
{
    public int maxPointsCount = 5000;
    public int regularGridSize = 100;

    private List<Vector3> _targetPCD;
    private List<Vector3[]> _candidatePCDs;
    [SerializeField]
    private List<GameObject> _candidateMeshes;
    private List<Vector3> _candidateInitPos;
    private List<Quaternion> _candidateInitRot;
    [SerializeField]
    private StateManagerTest _stateManager;
    [SerializeField]
    private DebugConsole debugConsole;
    private int _selectedCandidate = -1;
    private Matrix4x4 transformMatrix;
    private int[] _regularGrid;
    [SerializeField]
    private PointCloudRenderer _pointCloudRenderer;
#if ENABLE_WINMD_SUPPORT
    private PCDRegistration pcdRegistration;
#endif

    private void Awake()
    {
        _targetPCD = new List<Vector3>();
        _candidatePCDs = new List<Vector3[]>();
        //_candidateMeshes = new List<GameObject>();
        _candidateInitPos = new List<Vector3>();
        _candidateInitRot = new List<Quaternion>();
        _regularGrid = new int[regularGridSize * regularGridSize * regularGridSize];
        for (int i = 0; i < _regularGrid.Length; i++)
            _regularGrid[i] = -1;
    }
    private void Start()
    {
#if ENABLE_WINMD_SUPPORT
        pcdRegistration = new PCDRegistration();
#endif
        // Test function
        CreateCandidatesPCDs();

        // Only for this test. Should be called when candidate pcd have been uploaded.
        UpdateCandidatePCDs();

        for (int i = 0; i < _candidateMeshes.Count; i++)
        {
            _candidateMeshes[i].SetActive(false);
        }
    }

    public Vector3[] AppendCleanToTarget(ref Vector3[] points)
    {
        debugConsole.Println("Cleaning a " + _targetPCD.Count + " point cloud");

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

        debugConsole.Println("New point cloud has " + _targetPCD.Count + " points");

        return cleanPoints.ToArray();
    }

    public void AppendToTarget(ref Vector3[] points)
    {
        Vector3[] vector3s = AppendCleanToTarget(ref points);
        _pointCloudRenderer.AddPoints(ref vector3s, Color.gray);
    }

    public Vector3[] GetTargetPCD()
    {
        return _targetPCD.ToArray();
    }

    public void CreateCandidatesPCDs()
    {
        for (int i = 0; i < _candidateMeshes.Count; ++i)
        {
            var transform = _candidateMeshes[i].transform;
            var triangles = _candidateMeshes[i].GetComponent<MeshFilter>().mesh.triangles;
            var vertices = _candidateMeshes[i].GetComponent<MeshFilter>().mesh.vertices;

            _candidateInitPos.Add(transform.position);
            _candidateInitRot.Add(transform.rotation);
            _candidatePCDs.Add(new Vector3[maxPointsCount]);

            float invTotalArea = 0.0f;
            float[] areas = new float[triangles.Length / 3];

            // Compute every triangle and total mesh surface area
            for (int j = 0; j < triangles.Length; j += 3)
            {
                Vector3 a = transform.TransformPoint(vertices[triangles[j + 0]]);
                Vector3 b = transform.TransformPoint(vertices[triangles[j + 1]]);
                Vector3 c = transform.TransformPoint(vertices[triangles[j + 2]]);

                Vector3 ab = b - a;
                Vector3 ac = c - a;

                areas[j / 3] = Vector3.Cross(ab, ac).magnitude * 0.5f;
                invTotalArea += areas[j / 3];
            }

            invTotalArea = 1.0f / invTotalArea;

            // Compute point cloud from triangle mesh
            float error = 0.0f;
            int pointsCount = 0;
            for (int j = 0; j < areas.Length; j++)
            {
                float fWallPoints = areas[j] * invTotalArea * (float)maxPointsCount;
                float rWallPoints = Mathf.Round(fWallPoints + error);
                error += fWallPoints - rWallPoints;

                Vector3 a = transform.TransformPoint(vertices[triangles[3 * j + 0]]);
                Vector3 b = transform.TransformPoint(vertices[triangles[3 * j + 1]]);
                Vector3 c = transform.TransformPoint(vertices[triangles[3 * j + 2]]);

                Vector3 ab = b - a;
                Vector3 ac = c - a;

                for (int k = 0; k < (int)rWallPoints; k++)
                {
                    float u = UnityEngine.Random.Range(0.0f, 1.0f);
                    float v = UnityEngine.Random.Range(0.0f, 1.0f);

                    if (u + v > 1.0f)
                    {
                        u = 1.0f - u;
                        v = 1.0f - v;
                    }

                    float w = 1.0f - u - v;

                    _candidatePCDs[i][k + pointsCount] = a * u + b * v + c * w;
                    //normals[j + pointsCount] = Vector3.Cross(ab, ac).normalized;
                }

                pointsCount += (int)rWallPoints;
            }
        }
    }

    public void UpdateTargetPCD()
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

    public void UpdateCandidatePCDs()
    {
        foreach (var pcd in _candidatePCDs)
        {
            double[] pluginPoints = new double[pcd.Length * 3];

            for (int i = 0; i < pcd.Length; i++)
            {
                pluginPoints[3 * i + 0] = pcd[i].x;
                pluginPoints[3 * i + 1] = pcd[i].y;
                pluginPoints[3 * i + 2] = pcd[i].z;
            }

#if ENABLE_WINMD_SUPPORT
            pcdRegistration.AddCandidatePCD(pluginPoints);
#endif
        }
    }

    private void UpdateCandidateTransforms(ref Matrix4x4 transform)
    {
        for (int i = 0; i < _candidateMeshes.Count; i++)
        {
            _candidateMeshes[i].transform.position = transform.MultiplyPoint(_candidateInitPos[i]);
            _candidateMeshes[i].transform.rotation = transform.rotation * _candidateInitRot[i];
            _candidateMeshes[i].SetActive(true);
        }
    }

    public async void RegistrationAsync()
    {
        _stateManager.RegistrationStateTrue();
        try
        {
            await Task.Run(() => Registration(0.15, 0.9));
        }
        catch
        {
            //Debug.Log("Error");
        }
        _stateManager.RegistrationStateFalse();
    }

    public void Registration()
    {
        try
        {
            Registration(0.15, 0.9);
        }
        catch
        {
            debugConsole.Println("Error runnig registration");
        }
    }

    public void Registration(double voxelSize = 0.15, double correspondenceEdgeLength = 0.9)
    {
        debugConsole.Println("Starting registration");

        // Update target pcd in the plugin side
        UpdateTargetPCD();

        double[] transform = new double[16 * _candidatePCDs.Count];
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
            debugConsole.Println(_candidateMeshes[i].name + " result: " + fitness[i]);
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

        //debugText.text += "Matrix4x4:\n" + transformMat.ToString() + "\n";
        //debugText.text += "Fitness: " + fitness[0].ToString() + "\n";

        UpdateCandidateTransforms(ref transformMatrix);
        _stateManager.RegistrationStateFalse();

        debugConsole.Println("Registration done");
        debugConsole.Println("\n" + transformMatrix.ToString());
        debugConsole.Println("Fitness: " + bestFit);
        debugConsole.Println("Fitness ICP: " + fitnessICP);
    }

    public void ExportRegistrationResult()
    {
        if (_selectedCandidate == -1)
        {
            debugConsole.Println("ERROR: ¡No hay ningún resultado que exportar!");
            return;
        }

        string date = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
        string targetPath = Application.persistentDataPath + "/target-" + date + ".ply";
        string candidatePath = Application.persistentDataPath + "/candidate-" + date + ".ply";

        StreamWriter writer = new StreamWriter(targetPath);

        WritePLYHeader(ref writer, _targetPCD.Count);

        for (int i = 0; i < _targetPCD.Count; i++)
        {
            writer.WriteLine(_targetPCD[i].x + " " + _targetPCD[i].y + " " + _targetPCD[i].z);
        }

        writer.Close();

        writer = new StreamWriter(candidatePath);

        WritePLYHeader(ref writer, _candidatePCDs[_selectedCandidate].Length);

        for (int i = 0; i < _candidatePCDs[_selectedCandidate].Length; i++)
        {
            Vector3 point = transformMatrix.MultiplyPoint(_candidatePCDs[_selectedCandidate][i]);
            writer.WriteLine(point.x + " " + point.y + " " + point.z);
        }

        writer.Close();

        debugConsole.Println("Results exported successfully");
    }

    void WritePLYHeader(ref StreamWriter writer, int pointsCount)
    {
        // Magic number
        writer.WriteLine("ply");
        // Format
        writer.WriteLine("format ascii 1.0");
        // Comment
        writer.WriteLine("comment Created in BIM2XR Unity App");
        // Add element
        writer.WriteLine("element vertex " + pointsCount);
        // Add properties
        writer.WriteLine("property float x");
        writer.WriteLine("property float y");
        writer.WriteLine("property float z");
        // End header
        writer.WriteLine("end_header");
    }
}
