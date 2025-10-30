using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StartRegistryButton : MonoBehaviour
{
    public DataReceiver dataReceiver;
    public RegAlgorithmStateManager regAlgorythm; // Asigna aqu� tu RegAlgorythm
    public float maxRegistrationDuration = 60.0f;
    public GameObject scanningIndicator;
    public Color scanningColor = Color.red;
    public Color registrationColor = Color.yellow;

    [HideInInspector]
    public bool isScanning = false;
    [HideInInspector]
    public bool isRegistrating = false;
    private ButtonElements buttElems;
    private List<GameObject> activeModels = new List<GameObject>();

    public void Start()
    {
        buttElems = GetComponent<ButtonElements>();
    }

    public void ToggleScanning()
    {
        if (!isScanning && !isRegistrating)
        {
            StartRegistry();
            return;
        }
        
        if (isScanning && !isRegistrating)
        {
            EndRegistry();
            return;
        }
    }

    public void StartRegistry()
    {
        buttElems.togleIndicator.SetActive(true);
        isScanning = true;
        scanningIndicator.SetActive(true);
        regAlgorythm.InitRegistration();
        //Invoke(nameof(EndRegistry), maxRegistrationDuration);
        buttElems.buttonText.text = "Scanning";
        activeModels = dataReceiver.HideModels();
    }

    public async void EndRegistry()
    {
        buttElems.buttonText.text = "Registrating";
        isRegistrating = true;
        await regAlgorythm.StartRegistration();
        dataReceiver.currentRoom = regAlgorythm.roomSelected;
        scanningIndicator.SetActive(false);
        buttElems.buttonText.text = "Auto";
        isScanning = false;
        isRegistrating = false;

        if (activeModels.Count == 0)
        {
            dataReceiver.ShowAllModels();
        }
        else
        {
            dataReceiver.ShowModels(activeModels);
        }

        buttElems.togleIndicator.SetActive(false);
    }


}
