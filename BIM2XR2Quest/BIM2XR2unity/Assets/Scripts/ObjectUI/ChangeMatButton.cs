using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChangeMatButton : MonoBehaviour
{
    public Material newMaterial;
    public string buttonText;
    public ButtonElements referenceToBackPlate;

    public void Start()
    {
        referenceToBackPlate.buttonText.text = buttonText;
        referenceToBackPlate.BackplateImage.material = newMaterial;
    }

    public void ApplyMatToBackPlate()
    {
        referenceToBackPlate.BackplateImage.material = newMaterial;
    }
}
