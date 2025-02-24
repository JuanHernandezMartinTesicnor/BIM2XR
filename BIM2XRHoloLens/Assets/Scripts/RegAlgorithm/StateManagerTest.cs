using Microsoft.MixedReality.Toolkit.UI;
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
    private RegManagerTest _registrationManager;
    // Debug
    [SerializeField]
    private DebugConsole _console;
    [SerializeField]
    private Transform _cameraTransform;


    private void Start()
    {
        _pointCloud.SetActive(showCloud);
        _debugConsole.SetActive(debug);
        _exportButton.SetActive(debug);
        UpdateButtonText(ref _registrationText, registrationTitle, "Registrar la nube capturada con las distintas salas");
        UpdateButtonText(ref _showCloudText, showCloudDisabledTitle, "Visualizar nube de puntos capturada");
        UpdateButtonText(ref _captureCloudText, captureCloudDisabledTitle, "Iniciar captura de la nube de puntos con las Hololens 2");
        UpdateButtonText(ref _debugText, "Debug", "Mostrar consola de debug");
        UpdateButtonText(ref _exportText, "Exportar PLY", "Exporta las nubes de puntos obtenidas por el registro");
    }

    public void ToggleShowCloud()
    {
        showCloud = !showCloud;
        _pointCloud.SetActive(showCloud);

        if (showCloud)
        {
            UpdateButtonText(ref _showCloudText, showCloudEnabledTitle, "Ocultar nube de puntos capturada");
            //_registrationManager.CleanTargetPointCloud(1);
            Vector3[] pcd = _registrationManager.GetTargetPCD();
            _pointCloud.GetComponent<PointCloudRenderer>().AddPoints(ref pcd, Color.gray);
        }
        else
        {
            UpdateButtonText(ref _showCloudText, showCloudDisabledTitle, "Visualizar nube de puntos capturada");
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
            _console.Println(_cameraTransform.position.ToString());
            UpdateButtonText(ref _debugText, "Debug", "Ocultar consola de debug");
        }
        else
        {
            UpdateButtonText(ref _debugText, "Debug", "Mostrar consola de debug");
        }
    }

    public void RegistrationStateTrue()
    {
        registrationState = true;
        _registrationButton.enabled = false;

        UpdateButtonText(ref _registrationText, registrationTitle, "Registrando...");
    }

    public void RegistrationStateFalse()
    {
        registrationState = false;
        _registrationButton.enabled = true;

        UpdateButtonText(ref _registrationText, registrationTitle, "Registrar la nube capturada con las distintas salas");
    }

    public void ExportPLY()
    {
        _registrationManager.ExportRegistrationResult();
    }

    private void UpdateButtonText(ref TMP_Text text, string title, string subtitle = "")
    {
        text.text = title;
    }
}