using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ManualButton : MonoBehaviour
{
    public DataReceiver dataReceiver;
    public GameObject scaningIndicator;
    public Transform FollowCameraTransform;
    private bool isPositioning = false;

    public void SetQRPositionToModels()
    {
        isPositioning = !isPositioning;
        scaningIndicator.SetActive(isPositioning);
    }

    public void Update()
    {
        if (isPositioning && dataReceiver.qrDataReceiver.isInitialiced)
        {
            dataReceiver.qrDataReceiver.ApplyPositionAndRotationData( FollowCameraTransform );
        }
    }
}
