using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Threading.Tasks;
using TMPro;
using System;

#if ENABLE_WINMD_SUPPORT
using HL2UnityPlugin;
using Windows.Perception.Spatial;
using Windows.Perception.Spatial.Preview;
using Microsoft.MixedReality.OpenXR;
#endif

public class HL2CloudUpdater : ScriptableObject
{
#if ENABLE_WINMD_SUPPORT
    HL2ResearchMode researchMode;
    Windows.Perception.Spatial.SpatialCoordinateSystem unityWorldOrigin;
#endif
    private Pose pose = UnityEngine.Pose.identity;

    public void Init()
    {
        // https://learn.microsoft.com/en-us/dotnet/api/microsoft.mixedreality.openxr.perceptioninterop.getscenecoordinatesystem?view=mixedreality-openxr-plugin-1.11
#if ENABLE_WINMD_SUPPORT
        unityWorldOrigin = PerceptionInterop.GetSceneCoordinateSystem(pose) as Windows.Perception.Spatial.SpatialCoordinateSystem;

        researchMode = new HL2ResearchMode();

        // Depth sensor should be initialized in only one mode
        researchMode.InitializeLongDepthSensor();
        
        researchMode.InitializeSpatialCamerasFront();
        researchMode.SetReferenceCoordinateSystem(unityWorldOrigin);
        researchMode.SetPointCloudDepthOffset(0);

        // Depth sensor should be initialized in only one mode
        researchMode.StartLongDepthSensorLoop(true);
#endif
    }

    public Vector3[] GetNewPoints()
    {
#if ENABLE_WINMD_SUPPORT
        if (!researchMode.LongThrowPointCloudUpdated()) return new Vector3[0];

        float[] pointCloud = new float[] { };
        pointCloud = researchMode.GetLongThrowPointCloudBuffer();
            
        int pointCloudLength = pointCloud.Length / 3;
        Vector3[] pointCloudVector3 = new Vector3[pointCloudLength];

        if (pointCloudLength > 0)
        {
            for (int i = 0; i < pointCloudLength; i++)
            {
                pointCloudVector3[i] = new Vector3(pointCloud[3 * i], pointCloud[3 * i + 1], pointCloud[3 * i + 2]);
            }

            Debug.Log(pointCloudLength.ToString() + " new points captured");
        }
        else
        {
            Debug.Log("No points");
        }

        return pointCloudVector3;
#else
        return new Vector3[0];
#endif
    }
}
