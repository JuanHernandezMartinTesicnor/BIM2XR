using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GrapicsSettingsScript : MonoBehaviour
{
    public float maxFPS = 144f;
    //public bool enableShadows = false;

    // Start is called before the first frame update
    void Start()
    {
        // Set the target frame rate to the specified max FPS
        Application.targetFrameRate = (int)maxFPS;
    }
}
