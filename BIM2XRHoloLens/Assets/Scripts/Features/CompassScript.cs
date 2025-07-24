using System.Collections;
using System.Collections.Generic;
using Microsoft.MixedReality.Toolkit.UI;
using UnityEngine;

public class CompassScript : MonoBehaviour
{
    public bool useTrueHeading = false; // Use true heading (geographic north) or magnetic north
    public ButtonConfigHelper signal;

    void Start()
    {
        // Habilita el sensor del compás
        Input.compass.enabled = true;
        Input.location.Start(); // Necesario para algunas plataformas, aunque en HoloLens a veces no sea requerido
    }

    void Update()
    {
        if (Input.compass.enabled)
        {
            float heading = useTrueHeading ? Input.compass.trueHeading : Input.compass.magneticHeading;
            transform.rotation = Quaternion.Euler(0, -heading, 0);
        }
        else
        {
            Debug.Log("Compass not enabled");
        }
    }
}
