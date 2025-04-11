using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ManualButton : MonoBehaviour
{
    public DataReceiver dataReceiver;
    public GameObject scaningIndicator;
    public Transform FollowCameraTransform;
    private bool isPositioning = false;

    [HideInInspector]
    public bool isFirstTime = true;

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
            if (isFirstTime)
            {
                dataReceiver.hideModels();
                dataReceiver.showFavModel();
                dataReceiver.qrDataReceiver.ApplyPositionAndRotationData( FollowCameraTransform );
                isFirstTime = false;
            }
            
            dataReceiver.qrDataReceiver.StartMovingMovel( FollowCameraTransform );
        }
        else
        {
            dataReceiver.qrDataReceiver.StopMovingMovel( FollowCameraTransform );
        }
    }
}
