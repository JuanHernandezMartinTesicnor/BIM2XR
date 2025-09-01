using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FrezeModelButton : MonoBehaviour
{
    public DataReceiver dataReceiver;
    public Transform FollowCameraTransform;
    public GameObject scaningIndicator;

    [HideInInspector]
    public bool isPositioning = false;

    public void FrezzeButtonPressed()
    {
        isPositioning = !isPositioning;
        scaningIndicator.SetActive(isPositioning);

        if (isPositioning)
        {
            StartMovingMovel(FollowCameraTransform);
        }
        else
        {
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
