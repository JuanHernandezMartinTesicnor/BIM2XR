using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AutoButton : MonoBehaviour
{
    public SimilarRegResults similarRegResults;
    public GameObject CompleteRegistryButton;
    public GameObject LocalRegistryButton;
    public ButtonsManager buttonsManager;
    StartRegistryButton startRegistryButton;
    private bool isLocal;

    public void Awake()
    {
        isLocal = false;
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
            startRegistryButton.EndRegistry(isLocal);
            buttonsManager.CheckHiglightLocalRegBut();
            return;
        }

        buttonsManager.ToggleHighlightButton(gameObject);
        CompleteRegistryButton.SetActive(!CompleteRegistryButton.activeSelf);
        LocalRegistryButton.SetActive(!LocalRegistryButton.activeSelf);
    }

    public void FullRegistry()
    {
        isLocal = false;
        CallToRegistry();
    }

    public void LocalRegistry()
    {
        isLocal = true;
        CallToRegistry();
    }

    private void CallToRegistry()
    {
        startRegistryButton.StartRegistry();
        buttonsManager.roomChoosed = true;
        CompleteRegistryButton.SetActive(false);
        LocalRegistryButton.SetActive(false);
    }
}
