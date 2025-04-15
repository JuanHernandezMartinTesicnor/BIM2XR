using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ManualButton : MonoBehaviour
{
    public ButtonsManager buttonsManager;
    public DataReceiver dataReceiver;
    public Collider grabCollider;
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
        buttonsManager.ToggleHighlightButton( gameObject );

        if (isPositioning)
        {
            if (isFirstTime)
            {
                dataReceiver.hideModels();
                dataReceiver.showFavModel();
                dataReceiver.qrDataReceiver.ApplyPositionAndRotationData( FollowCameraTransform );
                isFirstTime = false;
            }
            
            grabCollider.enabled = true;
            dataReceiver.qrDataReceiver.StartMovingMovel( FollowCameraTransform );
        }
        else
        {
            grabCollider.enabled = false;
            dataReceiver.qrDataReceiver.StopMovingMovel( FollowCameraTransform );
        }
    }
}
