using Microsoft.MixedReality.Toolkit;
using Microsoft.MixedReality.Toolkit.UI;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using System.Threading.Tasks;


public class RegAlgorithmStateManager : MonoBehaviour
{
    [HideInInspector]
    public int roomSelected;
    [SerializeField]
    private GameObject _meshesParent;
    [HideInInspector]
    public Vector3 _initMeshesPos;
    [HideInInspector]
    public Quaternion _initMeshesRot;

    private RegistrationManager _registrationManager;
    private HL2CloudUpdater _cloudUpdater;
    // Use to debug and compare performance
    private ExportResults _exportResults;

    private bool _isRegistrationStarted = false;

    [SerializeField]
    private PointCloudRenderer _pcdR = null;

    public void InitStateManager()
    {
        roomSelected = -1;
        _cloudUpdater = new HL2CloudUpdater();
        _registrationManager = new RegistrationManager();
        _exportResults = new ExportResults();

        _registrationManager.Init();
        _cloudUpdater.Init();

        // Store inital position and rotation of the candidate meshes
        _initMeshesPos = _meshesParent.transform.position;
        _initMeshesRot = _meshesParent.transform.rotation;
    }

    public void InitRegistration()
    {
        _isRegistrationStarted = true;
    }

    private void LateUpdate()
    {
        if (!_isRegistrationStarted) return;

        Vector3[] newPoints = _cloudUpdater.GetNewPoints();
        if (newPoints.Length == 0) return;
        Vector3[] cleanPoints = _registrationManager.AppendToTarget(ref newPoints);
        _pcdR.AddPoints(ref cleanPoints);
    }

    private void DrawPCD(ref double[] points)
    {
        if (_pcdR == null) return;

        List<Vector3> pcdList = new List<Vector3>();
        for (int i = 0; i < points.Length / 3; i++)
        {
            Vector3 point = new Vector3((float)points[i * 3 + 0], (float)points[i * 3 + 1], (float)points[i * 3 + 2]);
            pcdList.Add(point);
        }

        Vector3[] pcd = pcdList.ToArray();
        _pcdR.AddPoints(ref pcd);
    }

    public void ReceivePoints(double[] points)
    {
        _registrationManager.SetCandidate(ref points);
        //DrawPCD(ref points);
    }


    public async Task StartLocalRegistration()
    {
        // Compute transform matrix
        Debug.Log(_registrationManager.GetCandidateCount());
        _registrationManager.roomSelected = roomSelected;
        Matrix4x4 transformMatrix = Matrix4x4.identity;
        transformMatrix = await Task.Run(() => _registrationManager.LocalRegistration());
        roomSelected = _registrationManager.roomSelected;

        // Export registration result and time metrics
        _exportResults.ExportRegistrationResult(ref _registrationManager);

        // Apply computed transform to the meshes parent.
        _meshesParent.transform.position = transformMatrix.MultiplyPoint(_initMeshesPos);
        _meshesParent.transform.rotation = transformMatrix.rotation * _initMeshesRot;

        // Clear target point cloud and point cloud renderer
        _pcdR.Clear();
        _registrationManager.CleanTarget();

        _isRegistrationStarted = false;
    }
    
    public async Task StartFullRegistration()
    {
        // Compute transform matrix
        Debug.Log(_registrationManager.GetCandidateCount());
        _registrationManager.roomSelected = roomSelected;
        Matrix4x4 transformMatrix = Matrix4x4.identity;
        transformMatrix = await Task.Run(() => _registrationManager.FullRegistration());
        roomSelected = _registrationManager.roomSelected;

        // Export registration result and time metrics
        _exportResults.ExportRegistrationResult(ref _registrationManager);

        // Apply computed transform to the meshes parent.
        _meshesParent.transform.position = transformMatrix.MultiplyPoint(_initMeshesPos);
        _meshesParent.transform.rotation = transformMatrix.rotation * _initMeshesRot;

        // Clear target point cloud and point cloud renderer
        _pcdR.Clear();
        _registrationManager.CleanTarget();

        _isRegistrationStarted = false;
    }
}
