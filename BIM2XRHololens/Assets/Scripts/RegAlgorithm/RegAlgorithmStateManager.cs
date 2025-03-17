using Microsoft.MixedReality.Toolkit;
using Microsoft.MixedReality.Toolkit.UI;
using TMPro;
using UnityEngine;


public class RegAlgorithmStateManager : MonoBehaviour
{
    [SerializeField]
    private GameObject _meshesParent;
    private Vector3 _initMeshesPos;
    private Quaternion _initMeshesRot;
    private RegistrationManager _registrationManager;
    private HL2CloudUpdater _cloudUpdater;

    private bool _isRegistrationStarted = false;
    private bool _isRegistrationFinished = false;

    public void InitStateManager()
    {
        _cloudUpdater = new HL2CloudUpdater();
        _registrationManager = new RegistrationManager();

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
        if (_isRegistrationFinished) return;

        Vector3[] newPoints = _cloudUpdater.GetNewPoints();
        if (newPoints.Length == 0) return;
        Vector3[] cleanPoints = _registrationManager.AppendToTarget(ref newPoints);
    }


    public void ReceivePoints(double[] points)
    {
        _registrationManager.SetCandidate(ref points);
    }

    public void StartRegistration()
    {
        // Compute transform matrix
        Debug.Log(_registrationManager.GetCandidateCount());
        Matrix4x4 transformMatrix = _registrationManager.Registration();

        // Apply computed transform to the meshes parent.
        _meshesParent.transform.position = transformMatrix.MultiplyPoint(_initMeshesPos);
        _meshesParent.transform.rotation = transformMatrix.rotation * _initMeshesRot;

        // Make meshes visible
        _meshesParent.SetChildrenActive(true);

        _isRegistrationFinished = true;
    }
}
