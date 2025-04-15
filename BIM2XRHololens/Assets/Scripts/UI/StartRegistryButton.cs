using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Microsoft.MixedReality.Toolkit.UI;

public class StartRegistryButton : MonoBehaviour
{
    public ButtonsManager buttonsManager;
    public DataReceiver dataReceiver;
    public RegAlgorithmStateManager regAlgorythm; // Asigna aqu� tu RegAlgorythm
    public float maxRegistrationDuration = 60.0f;
    public GameObject scanningIndicator;
    public Color scanningColor = Color.red;
    public Color registrationColor = Color.yellow;
    public ManualButton manualButton;

    private bool isScanning = false;
    private bool isRegistrating = false;
    private ButtonConfigHelper buttonConfigHelper;
    private Material scanningIndicatorMat;

    public void Start()
    {
        buttonConfigHelper = GetComponent<ButtonConfigHelper>();
        scanningIndicatorMat = scanningIndicator.GetComponent<Renderer>().material;
    }

    public void StartRegistry()
    {
        if (isRegistrating) return;

        if (isScanning)
        {
            EndRegistry();
            return;
        }

        buttonsManager.ToggleHighlightButton(gameObject);
        manualButton.isFirstTime = true;
        dataReceiver.qrDataReceiver.ResetPositionAndRotation();
        isScanning = true;
        scanningIndicator.SetActive(true);
        regAlgorythm.InitRegistration();
        //Invoke(nameof(EndRegistry), maxRegistrationDuration);
        buttonConfigHelper.MainLabelText = "Scanning";
        scanningIndicatorMat.color = scanningColor;
        dataReceiver.hideModels();
    }

    public async void EndRegistry()
    {
        dataReceiver.showFavModel();
        scanningIndicatorMat.color = registrationColor;
        buttonConfigHelper.MainLabelText = "Registrating";
        isRegistrating = true;
        await regAlgorythm.StartRegistration();
        scanningIndicator.SetActive(false);
        buttonConfigHelper.MainLabelText = "Auto";
        isScanning = false;
        isRegistrating = false;
        buttonsManager.ToggleHighlightButton(gameObject);
    }
}
