using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LayerButton : MonoBehaviour
{
    [HideInInspector]
    public GameObject model;
    public GameObject toggledIndicator;
    [HideInInspector]
    public LayerButtons layerButtons;
    public bool toggleMode = false;

    public void ShowLayer()
    {
        if (toggleMode)
        {
            layerButtons.ToggleButton( model, this );
            return;
        }
        layerButtons.ChooseLayer( model );
        toggledIndicator.SetActive( true );
    }
}
