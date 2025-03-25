using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ManualButton : MonoBehaviour
{
    public DataReceiver dataReceiver;
    
    public void SetQRPositionToModels()
    {
        dataReceiver.qrDataReceiver.ApplyPositionAndRotationData();
    }
}
