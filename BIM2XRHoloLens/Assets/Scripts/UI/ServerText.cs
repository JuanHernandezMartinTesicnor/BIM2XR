using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ServerText : MonoBehaviour
{
    public ButtonsManager buttonsManager;
    public GameObject hideUIButton;

    public TextMeshPro text;


    public void DataReceived()
    {
        buttonsManager.buttonsParent.SetActive(true);
        buttonsManager.ResetButtons();
        this.gameObject.SetActive(false);
        hideUIButton.SetActive(true);
    }

    public void ChangeText(string newText)
    {
        text.text = newText;
    }
}
