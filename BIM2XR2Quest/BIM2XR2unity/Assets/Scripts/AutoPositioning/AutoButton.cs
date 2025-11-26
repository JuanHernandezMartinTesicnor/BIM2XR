using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AutoButton : MonoBehaviour
{
    public DepthRaycast depthRaycast;
    public bool isScanning = false;

    public void ToggleScanner()
    {
        isScanning = !isScanning;
        depthRaycast.SetScanning(isScanning);
        //depthRaycast.VisualizeRaycast();
    }
}
