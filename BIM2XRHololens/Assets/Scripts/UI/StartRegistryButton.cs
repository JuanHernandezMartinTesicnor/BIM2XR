using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Microsoft.MixedReality.Toolkit.UI;

public class StartRegistryButton : MonoBehaviour
{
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
#if ENABLE_WINMD_SUPPORT

        if (isScanning)
        {
            EndRegistry();
            return;
        }

        isScanning = true;
        scanningIndicator.SetActive(true);
        regAlgorythm.InitRegistration();
        Invoke(nameof(EndRegistry), RegistrationDuration);
        buttonConfigHelper.MainLabelText = "Scanning";
#endif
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
