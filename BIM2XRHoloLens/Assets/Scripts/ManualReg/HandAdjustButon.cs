using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HandAdjustButon : MonoBehaviour
{
    public Collider grabCollider;
    public GameObject scaningIndicator;

    [HideInInspector]
    public bool isPositioning = false;

    public void HandAdjustButtonPressed()
    {   
        isPositioning = !isPositioning;
        scaningIndicator.SetActive(isPositioning);

        if (isPositioning)
        {
            grabCollider.enabled = true;
        }
        else
        {
            grabCollider.enabled = false;
        }
    }
}
