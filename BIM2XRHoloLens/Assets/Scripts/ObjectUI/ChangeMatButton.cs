using System.Collections;
using System.Collections.Generic;
using Microsoft.MixedReality.Toolkit.UI;
using UnityEngine;

public class ChangeMatButton : MonoBehaviour
{
    public Material newMaterial;
    public string buttonText;


    private ButtonConfigHelper buttonConfigHelper;
    public ReferenceToBackPlate referenceToBackPlate;

    public void Start()
    {
        buttonConfigHelper = GetComponent<ButtonConfigHelper>();
        if (buttonConfigHelper != null)
        {
            buttonConfigHelper.MainLabelText = buttonText;
        }
        referenceToBackPlate.backPlateRenderer.material = newMaterial;
    }

    public void ApplyMatToBackPlate()
    {
        referenceToBackPlate.backPlateRenderer.material = newMaterial;
    }
}
