using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AutoButton : MonoBehaviour
{
    public GameObject CompleteRegistryButton;
    public GameObject LocalRegistryButton;
    public ButtonsManager buttonsManager;

    public void AutoButtonPressed()
    {
        buttonsManager.ToggleHighlightButton(gameObject);
        CompleteRegistryButton.SetActive(!CompleteRegistryButton.activeSelf);
        LocalRegistryButton.SetActive(!LocalRegistryButton.activeSelf);
    }
}
