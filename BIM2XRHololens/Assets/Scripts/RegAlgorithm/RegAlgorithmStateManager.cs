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
    // For test
    [SerializeField]
    private CandidateSimulator _candidateSimulator;
    // Debug
    [SerializeField]
    private Transform _cameraTransform;
    private ExportResults _exportResults;
    private bool _isRegistrationStarted = false;

    public void InitRegistration()
    {
        _cloudUpdater = new HL2CloudUpdater();
        _registrationManager = new RegistrationManager();
        _exportResults = new ExportResults();

        _registrationManager.Init();
        _cloudUpdater.Init();

        // PCD generation
        _candidateSimulator.CreateCandidatesPCDs();
        _candidateSimulator.UploadPCDs(ref _registrationManager);

        // Store inital position and rotation of the candidate meshes
        _initMeshesPos = _meshesParent.transform.position;
        _initMeshesRot = _meshesParent.transform.rotation;

        _isRegistrationStarted = true;
    }

    private void LateUpdate()
    {
        if(!_isRegistrationStarted) return;

        Vector3[] newPoints = _cloudUpdater.GetNewPoints();
        if (newPoints.Length == 0) return;
        Vector3[] cleanPoints = _registrationManager.AppendToTarget(ref newPoints);   
    }

    public void StartRegistration()
    {
        // Compute transform matrix
        Matrix4x4 transformMatrix = _registrationManager.Registration();

        // Apply computed transform to the meshes parent.
        _meshesParent.transform.position = transformMatrix.MultiplyPoint(_initMeshesPos);
        _meshesParent.transform.rotation = transformMatrix.rotation * _initMeshesRot;

        // Make meshes visible
        _meshesParent.SetChildrenActive(true);
    }

    public void ExportPLY()
    {
        _exportResults.ExportRegistrationResult(ref _registrationManager);
    }

    private void UpdateButtonText(ref TMP_Text text, string title, string subtitle = "")
    {
        text.text = title;
    }
}
