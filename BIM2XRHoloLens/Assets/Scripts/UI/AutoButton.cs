using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AutoButton : MonoBehaviour
{
    public ButtonsManager buttonsManager;
    StartRegistryButton startRegistryButton;

    public void Awake()
    {
        startRegistryButton = GetComponent<StartRegistryButton>();
    }

    public void AutoButtonPressed()
    {

        if (startRegistryButton.isRegistrating)
        {
            return;
        }

        if (startRegistryButton.isScanning)
        {
            startRegistryButton.EndRegistry();
            return;
        }

        buttonsManager.ToggleHighlightButton(gameObject);
        startRegistryButton.StartRegistry();
        buttonsManager.roomChoosed = true;
        buttonsManager.parentButtonsManager.roomChoosed = true;
    }
}