using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MoveModel : MonoBehaviour
{
    public ButtonsManager buttonsManager;
    public DataReceiver dataReceiver;
    public Collider grabCollider;
    public GameObject scaningIndicator;
    public Transform FollowCameraTransform;

    [HideInInspector]
    public bool isPositioning = false;

    [HideInInspector]
    public bool isFirstTime = true;

    public void MoveModelButtonPressed()
    {   
        buttonsManager.ToggleHighlightButton(gameObject);
        isPositioning = !isPositioning;
        scaningIndicator.SetActive(isPositioning);

        if (isPositioning)
        {
            grabCollider.enabled = true;
            StartMovingMovel( FollowCameraTransform );
        }
        else
        {
            grabCollider.enabled = false;
            StopMovingMovel();
        }
    }


    public void StartMovingMovel(Transform followCameraTransform)
    {
        dataReceiver.gameObject.transform.SetParent(followCameraTransform);
    }

    public void StopMovingMovel()
    {
        dataReceiver.gameObject.transform.SetParent(null);
    }
}
