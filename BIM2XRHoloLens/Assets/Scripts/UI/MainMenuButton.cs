using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MainMenuButton : MonoBehaviour
{
    public ButtonsManager buttonsManager;
    public List<GameObject> subButtons;

    public void MenuButtonPressed()
    {   
        buttonsManager.ToggleHighlightButton( gameObject );

        foreach (GameObject button in subButtons)
        {
            button.SetActive(!button.activeSelf);
        }
    }
}
