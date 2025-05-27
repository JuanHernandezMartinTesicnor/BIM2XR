using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Microsoft.MixedReality.Toolkit.UI;

public class StartRegistryButton : MonoBehaviour
{
    public GameObject localRegButton;
    public GameObject fullRegButton;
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
        isScanning = true;
        scanningIndicator.SetActive(true);
        regAlgorythm.InitRegistration();
        //Invoke(nameof(EndRegistry), maxRegistrationDuration);
        buttonConfigHelper.MainLabelText = "Scanning";
        scanningIndicatorMat.color = scanningColor;
        activeModels = dataReceiver.HideModels();
    }

    public async void EndRegistry( bool islocal )
    {
        scanningIndicatorMat.color = registrationColor;
        buttonConfigHelper.MainLabelText = "Registrating";
        isRegistrating = true;
        if (islocal)
        {
            await regAlgorythm.StartLocalRegistration();
        }
        else
        {
            await regAlgorythm.StartFullRegistration();
        }
        
        dataReceiver.currentRoom = regAlgorythm.roomSelected;
        scanningIndicator.SetActive(false);
        buttonConfigHelper.MainLabelText = "Auto";
        isScanning = false;
        isRegistrating = false;
        localRegButton.SetActive(true);
        fullRegButton.SetActive(true);

        if (activeModels.Count == 0)
        {
            dataReceiver.ShowAllModels();
        }
        else
        {
            dataReceiver.ShowModels(activeModels);
        }
    }


}
