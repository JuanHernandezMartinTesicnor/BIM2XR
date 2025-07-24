using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ServerText : MonoBehaviour
{
    public ButtonsManager buttonsManager;
    public GameObject hideUIButton;


    public void DataReceived()
    {
        buttonsManager.buttonsParent.SetActive(true);
        buttonsManager.ResetButtons();
        this.gameObject.SetActive(false);
        hideUIButton.SetActive(true);
    }
}
