using Microsoft.MixedReality.Toolkit;
using Microsoft.MixedReality.Toolkit.UI;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;

public class StateManagerTest : MonoBehaviour
{
    public bool registrationState = false;
    public bool showCloud = false;
    public bool captureCloud = false;
    public bool debug = false;

    public float buttonTextSize = 0.04f;

    public string registrationTitle = "Registro";
    public string showCloudEnabledTitle = "Ocultar nube";
    public string showCloudDisabledTitle = "Mostrar nube";
    public string captureCloudEnabledTitle = "Detener captura";
    public string captureCloudDisabledTitle = "Capturar";
    public string exportTitle = "Exportar PLY";

    [SerializeField]
    private PressableButton _registrationButton;
    [SerializeField]
    private GameObject _pointCloud;
    [SerializeField]
    private GameObject _debugConsole;
    [SerializeField]
    private GameObject _exportButton;
    [SerializeField]
    private TMP_Text _registrationText;
    [SerializeField]
    private TMP_Text _showCloudText;
    [SerializeField]
    private TMP_Text _captureCloudText;
    [SerializeField]
    private TMP_Text _debugText;
    [SerializeField]
    private TMP_Text _exportText;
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

    private void Awake()
    {
        _cloudUpdater = new HL2CloudUpdater();
        _registrationManager = new RegistrationManager();
        _exportResults = new ExportResults();

        _registrationManager.Init();
        _cloudUpdater.Init();
    }

    private void Start()
    {
        // GUI
        _pointCloud.SetActive(showCloud);
        _debugConsole.SetActive(debug);
        _exportButton.SetActive(debug);
        UpdateButtonText(ref _registrationText, registrationTitle, "Registrar la nube capturada con las distintas salas");
        UpdateButtonText(ref _showCloudText, showCloudDisabledTitle, "Visualizar nube de puntos capturada");
        UpdateButtonText(ref _captureCloudText, captureCloudDisabledTitle, "Iniciar captura de la nube de puntos con las Hololens 2");
        UpdateButtonText(ref _debugText, "Debug", "Mostrar consola de debug");
        UpdateButtonText(ref _exportText, "Exportar PLY", "Exporta las nubes de puntos obtenidas por el registro");

        // PCD generation
        _candidateSimulator.CreateCandidatesPCDs();
        _candidateSimulator.UploadPCDs(ref _registrationManager);

        // Store inital position and rotation of the candidate meshes
        _initMeshesPos = _meshesParent.transform.position;
        _initMeshesRot = _meshesParent.transform.rotation;
    }

    private void LateUpdate()
    {
        if (!captureCloud) return;

        Vector3[] newPoints = _cloudUpdater.GetNewPoints();

        if (newPoints.Length == 0) return;
        
        // Pass newPoints as dummy for camera normals
        Vector3[] cleanPoints = _registrationManager.AppendToTarget(ref newPoints, ref newPoints);

        if (showCloud)
        {
            _pointCloud.GetComponent<PointCloudRenderer>().AddPoints(ref cleanPoints);
        }
        
    }

    #region Button Callbacks

    public void ToggleShowCloud()
    {
        showCloud = !showCloud;
        _pointCloud.SetActive(showCloud);

        if (showCloud)
        {
            UpdateButtonText(ref _showCloudText, showCloudEnabledTitle, "Ocultar nube de puntos capturada");

            Vector3[] points, normals;
            _registrationManager.GetTargetPCD(out points, out normals);
            _pointCloud.GetComponent<PointCloudRenderer>().AddPoints(ref points);
        }
        else
        {
            UpdateButtonText(ref _showCloudText, showCloudDisabledTitle, "Visualizar nube de puntos capturada");
            _pointCloud.GetComponent<PointCloudRenderer>().Clear();
        }
    }

    public void ToggleCaptureCloud()
    {
        captureCloud = !captureCloud;
        if (captureCloud)
        {
            UpdateButtonText(ref _captureCloudText, captureCloudEnabledTitle, "Parar captura de la nube de puntos con las Hololens 2");
        }
        else
        {
            UpdateButtonText(ref _captureCloudText, captureCloudDisabledTitle, "Iniciar captura de la nube de puntos con las Hololens 2");
        }
    }

    public void ToggleDebug()
    {
        debug = !debug;
        _debugConsole.SetActive(debug);
        _exportButton.SetActive(debug);
        if (debug)
        {
            Debug.Log(_cameraTransform.position.ToString());
            UpdateButtonText(ref _debugText, "Debug", "Ocultar consola de debug");
        }
        else
        {
            UpdateButtonText(ref _debugText, "Debug", "Mostrar consola de debug");
        }
    }

    public async void StartRegistration()
    {
        UpdateButtonText(ref _registrationText, "Registrando...");

        // Compute transform matrix
        Matrix4x4 transformMatrix = await Task.Run(() => _registrationManager.Registration());

        // Apply computed transform to the meshes parent.
        _meshesParent.transform.position = transformMatrix.MultiplyPoint(_initMeshesPos);
        _meshesParent.transform.rotation = transformMatrix.rotation * _initMeshesRot;

        // Make meshes visible
        _meshesParent.SetChildrenActive(true);

        UpdateButtonText(ref _registrationText, registrationTitle);
    }

    public void ExportPLY()
    {
        _exportResults.ExportRegistrationResult(ref _registrationManager);
    }

    private void UpdateButtonText(ref TMP_Text text, string title, string subtitle = "")
    {
        text.text = title;
    }

    #endregion
}