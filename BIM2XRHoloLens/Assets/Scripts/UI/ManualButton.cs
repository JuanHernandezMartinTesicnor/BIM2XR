using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ManualButton : MonoBehaviour
{
    public DataReceiver dataReceiver;
    public GameObject scaningIndicator;
    public Transform FollowCameraTransform;
    private bool isPositioning = false;

    private bool firstTime = true;

    public void SetQRPositionToModels()
    {   
        if( !dataReceiver.qrDataReceiver.isInitialiced)
        {
            return;
        }

        isPositioning = !isPositioning;
        scaningIndicator.SetActive(isPositioning);

        if (isPositioning)
        {
            if (firstTime)
            {
                dataReceiver.qrDataReceiver.ApplyPositionAndRotationData( FollowCameraTransform );
                firstTime = false;
            }
            
            dataReceiver.qrDataReceiver.StartMovingMovel( FollowCameraTransform );
        }
        else
        {
            dataReceiver.qrDataReceiver.StopMovingMovel( FollowCameraTransform );
        }
    }
}
