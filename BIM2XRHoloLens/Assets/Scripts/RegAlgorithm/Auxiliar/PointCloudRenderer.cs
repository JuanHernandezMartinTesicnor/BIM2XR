using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public class PointCloudRenderer : MonoBehaviour
{
    public Material mat;

    private List<Vector3> _pointsList;
    private ComputeBuffer _pointBuffer;
    private int _pointCount = 0;

    private void Awake()
    {
        _pointsList = new List<Vector3>();
    }

    private void OnRenderObject()
    {
        if (_pointBuffer == null || mat == null) return;

        // Set render pass
        mat.SetPass(0);

        // Draw points
        Graphics.DrawProceduralNow(MeshTopology.Points, _pointCount);
    }

    private void OnDisable()
    {
        Clear();
    }

    private void OnEnable()
    {
        StartCoroutine(UpdatePoints(new Vector3[0]));
    }

    public void AddPoints(ref Vector3[] points)
    {
        StartCoroutine(UpdatePoints(points));
    }

    public void Clear()
    {
        if (_pointBuffer != null) _pointBuffer.Release();
        _pointsList.Clear();
        _pointCount = 0;
    }

    private IEnumerator UpdatePoints(Vector3[] points)
    {
        // Add new points to the list
        foreach (var point in points)
        {
            _pointsList.Add(point);
        }

        _pointCount = _pointsList.Count;

        if (_pointCount > 0)
        {
            // Release the buffer if it already exists
            if (_pointBuffer != null) _pointBuffer.Release();

            // Create a new Compute Buffer and fill it
            _pointBuffer = new ComputeBuffer(_pointCount, sizeof(float) * 3);
            _pointBuffer.SetData(_pointsList.ToArray());

            // Upload the buffer and its count to the material
            mat.SetBuffer("_PointBuffer", _pointBuffer);
        }

        yield return null;
    }
}
