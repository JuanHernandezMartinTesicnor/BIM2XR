using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ManualButton : MonoBehaviour
{
    public ButtonsManager buttonsManager;
    public MoveModel moveModel;
    public List<GameObject> manualButtons;

    public void ShowManualButtons()
    {   
        if( moveModel.isPositioning )
        {
            moveModel.MoveModelButtonPressed();
        }
        
        buttonsManager.ToggleHighlightButton( gameObject );

        foreach (GameObject button in manualButtons)
        {
            button.SetActive(!button.activeSelf);
        }
    }
}
