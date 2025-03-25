using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Microsoft.MixedReality.Toolkit.UI;

public class StartRegistryButton : MonoBehaviour
{
    public DataReceiver dataReceiver;
    public RegAlgorithmStateManager regAlgorythm; // Asigna aqu� tu RegAlgorythm
    public float maxRegistrationDuration = 20.0f;
    public GameObject scanningIndicator;

    private bool isScanning = false;
    private ButtonConfigHelper buttonConfigHelper;

    public void Start()
    {
        buttonConfigHelper = GetComponent<ButtonConfigHelper>();
    }

    public void StartRegistry()
    {

        if (isScanning)
        {
            EndRegistry();
            return;
        }

        dataReceiver.qrDataReceiver.ResetPositionAndRotation();
        isScanning = true;
        scanningIndicator.SetActive(true);
        regAlgorythm.InitRegistration();
        Invoke(nameof(EndRegistry), maxRegistrationDuration);
        buttonConfigHelper.MainLabelText = "Scanning";
    }

    public void EndRegistry()
    {
        isScanning = false;
        scanningIndicator.SetActive(false);
        regAlgorythm.StartRegistration();
        scanningIndicator.SetActive(true);
        buttonConfigHelper.MainLabelText = "Auto";
    }
}
