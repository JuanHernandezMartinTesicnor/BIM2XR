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

    private bool isScanning = false;
    private bool isRegistrating = false;
    private ButtonConfigHelper buttonConfigHelper;
    private Material scanningIndicatorMat;
    private List<GameObject> activeModels = new List<GameObject>();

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

        isScanning = true;
        scanningIndicator.SetActive(true);
        regAlgorythm.InitRegistration();
        //Invoke(nameof(EndRegistry), maxRegistrationDuration);
        buttonConfigHelper.MainLabelText = "Scanning";
        scanningIndicatorMat.color = scanningColor;
        activeModels = dataReceiver.HideModels();
    }

    public async void EndRegistry()
    {
        scanningIndicatorMat.color = registrationColor;
        buttonConfigHelper.MainLabelText = "Registrating";
        isRegistrating = true;
        await regAlgorythm.StartRegistration();
        dataReceiver.currentRoom = regAlgorythm.roomSelected;
        scanningIndicator.SetActive(false);
        buttonConfigHelper.MainLabelText = "Auto";
        isScanning = false;
        isRegistrating = false;
        buttonsManager.roomChoosed = true;

        if (activeModels.Count == 0)
        {
            dataReceiver.ShowAllModels();
        }
        else
        {
            dataReceiver.ShowModels(activeModels);
        }

    }

    public void StartLocalRegistry()
    {
        return;
        
        if (isRegistrating) return;

        if (isScanning)
        {
            EndRegistry();
            return;
        }

        isScanning = true;
        scanningIndicator.SetActive(true);
        //regAlgorythm.InitRegistration();
        //regAlgorythm.InitLocalRegistration( dataReceiver.currentRoom );
        //Invoke(nameof(EndRegistry), maxRegistrationDuration);
        buttonConfigHelper.MainLabelText = "Scanning";
        scanningIndicatorMat.color = scanningColor;
        activeModels = dataReceiver.HideModels();
    }
}
