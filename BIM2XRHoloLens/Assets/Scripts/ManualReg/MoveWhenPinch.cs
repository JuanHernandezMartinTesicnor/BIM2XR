using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MoveWhenPinch : MonoBehaviour
{
    private DataReceiver dataReceiver;
    public Transform FollowCameraTransform;

    void Start()
    {
        dataReceiver = GetComponent<DataReceiver>();
    }

    public void StartPich()
    {
        dataReceiver.qrDataReceiver.StopMovingMovel(FollowCameraTransform);
    }

    public void StopPivh()
    {
        dataReceiver.qrDataReceiver.StartMovingMovel(FollowCameraTransform);
    }
}
