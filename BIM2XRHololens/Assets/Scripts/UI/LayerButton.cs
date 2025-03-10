using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LayerButton : MonoBehaviour
{
    [HideInInspector]
    public GameObject model;
    [HideInInspector]
    public LayerButtons layerButtons;

    public void ShowLayer()
    {
        layerButtons.ShowLayer( model );
    }
}
