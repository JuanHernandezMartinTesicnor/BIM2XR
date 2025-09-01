using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChangeMatButton : MonoBehaviour
{
    public Material newMaterial;
    public string buttonText;


    private ButtonElements butElem;

    public void Start()
    {
        butElem = GetComponent<ButtonElements>();
        butElem.buttonText.text = buttonText;
        butElem.BackplateImage.material = newMaterial;
    }

    public void ApplyMatToBackPlate()
    {
        butElem = GetComponent<ButtonElements>();
        Material uiMat = new Material(Shader.Find("UI/Default"));
        uiMat.mainTexture = newMaterial.mainTexture;
        uiMat.color = newMaterial.color;
        butElem.BackplateImage.material = uiMat;
        //butElem.BackplateImage.material = newMaterial;
    }
}
