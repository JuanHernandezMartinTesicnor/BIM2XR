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

    public void SetQRPositionToModels()
    {   
        if( !dataReceiver.qrDataReceiver.isInitialiced)
        {
            return;
        }

        buttonsManager.ToggleHighlightButton(gameObject);
        isPositioning = !isPositioning;
        scaningIndicator.SetActive(isPositioning);

        if (isPositioning)
        {
            /*
            if (isFirstTime)
            {
                dataReceiver.hideModels();
                dataReceiver.showFavModel();
                dataReceiver.qrDataReceiver.ApplyPositionAndRotationData( FollowCameraTransform );
                isFirstTime = false;
            }
            */
            
            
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
