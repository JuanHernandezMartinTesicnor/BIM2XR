using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CandidateSimulator : MonoBehaviour
{
    public int maxPointsCount = 5000;

    [SerializeField]
    private List<GameObject> _Meshes;
    private List<Vector3[]> _PCDs;

    // Start is called before the first frame update
    void Awake()
    {
        _PCDs = new List<Vector3[]>();

        for (int i = 0; i < _Meshes.Count; i++)
        {
            _Meshes[i].SetActive(false);
        }
    }

    public void CreateCandidatesPCDs()
    {
        for (int i = 0; i < _Meshes.Count; ++i)
        {
            var transform = _Meshes[i].transform;
            var triangles = _Meshes[i].GetComponent<MeshFilter>().mesh.triangles;
            var vertices = _Meshes[i].GetComponent<MeshFilter>().mesh.vertices;

            _PCDs.Add(new Vector3[maxPointsCount]);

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

                    _PCDs[i][k + pointsCount] = a * u + b * v + c * w;
                }

                pointsCount += (int)rWallPoints;
            }
        }
    }

    public void UploadPCDs(ref RegistrationManager manager)
    {
        foreach (var pcd in _PCDs)
        {
            double[] pluginPoints = new double[pcd.Length * 3];

            for (int i = 0; i < pcd.Length; i++)
            {
                pluginPoints[3 * i + 0] = pcd[i].x;
                pluginPoints[3 * i + 1] = pcd[i].y;
                pluginPoints[3 * i + 2] = pcd[i].z;
            }

            // FIX ME: Should be points and normals not 2x points
            manager.SetCandidate(ref pluginPoints, ref pluginPoints);
        }
    }
}
