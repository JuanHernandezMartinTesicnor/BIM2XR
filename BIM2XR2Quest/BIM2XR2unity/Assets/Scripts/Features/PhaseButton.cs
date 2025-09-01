using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PhaseButton : MonoBehaviour
{
    [HideInInspector]
    public GameObject model;
    public GameObject toggledIndicator;
    [HideInInspector]
    public PhaseButtons PhaseButtons;

    public void ShowPhase()
    {
        PhaseButtons.ChooseLayer(model);
        toggledIndicator.SetActive( true );
    }
}
