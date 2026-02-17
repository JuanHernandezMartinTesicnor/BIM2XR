using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AutoButton : MonoBehaviour
{
    public DepthRaycast depthRaycast;
    public bool isScanning = false;

    public AutoPositioning autoPositioning;

    public void ToggleScanner()
    {
        isScanning = !isScanning;
        depthRaycast.SetScanning(isScanning);

        if(!isScanning)
        {
            autoPositioning.AutoPositionSttart();
        }
        //depthRaycast.VisualizeRaycast();
    }
}
