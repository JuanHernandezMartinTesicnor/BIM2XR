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

public class HL2CloudUpdater : MonoBehaviour
{
#if ENABLE_WINMD_SUPPORT
    HL2ResearchMode researchMode;
    Windows.Perception.Spatial.SpatialCoordinateSystem unityWorldOrigin;
#endif
    public RegManagerTest registrationManager;
    public StateManagerTest stateManager;

    [SerializeField]
    private GameObject _pointCloudRendererGO;
    private PointCloudRenderer _pointCloudRenderer;
    [SerializeField]
    private DebugConsole debugConsole;
    private Pose pose = UnityEngine.Pose.identity;
    [SerializeField]
    private Transform _cameraTransform;

    private void Awake()
    {
        // https://learn.microsoft.com/en-us/dotnet/api/microsoft.mixedreality.openxr.perceptioninterop.getscenecoordinatesystem?view=mixedreality-openxr-plugin-1.11
#if ENABLE_WINMD_SUPPORT
        unityWorldOrigin = PerceptionInterop.GetSceneCoordinateSystem(pose) as Windows.Perception.Spatial.SpatialCoordinateSystem;

        researchMode = new HL2ResearchMode();
#endif
    }

    // Start is called before the first frame update
    void Start()
    {
        if (_pointCloudRendererGO != null)
        {
            _pointCloudRenderer = _pointCloudRendererGO.GetComponent<PointCloudRenderer>();
        }

#if ENABLE_WINMD_SUPPORT

        //researchMode = new HL2ResearchMode();

        // Depth sensor should be initialized in only one mode
        researchMode.InitializeLongDepthSensor();
        
        researchMode.InitializeSpatialCamerasFront();
        researchMode.SetReferenceCoordinateSystem(unityWorldOrigin);
        researchMode.SetPointCloudDepthOffset(0);

        // Depth sensor should be initialized in only one mode
        researchMode.StartLongDepthSensorLoop(true);

        //researchMode.StartSpatialCamerasFrontLoop();
#endif
    }

    // Update is called once per frame
    void LateUpdate()
    {
        if (stateManager.captureCloud)
        {
            try
            {
#if ENABLE_WINMD_SUPPORT
                // Update point cloud.
                UpdatePointCloud();
#endif
            }
            catch
            {
                debugConsole.Println("Error updating point cloud.");
            }
        }
    }

    private void UpdatePointCloud()
    {
#if ENABLE_WINMD_SUPPORT
        if (!researchMode.LongThrowPointCloudUpdated()) return;

        float[] pointCloud = new float[] { };
        pointCloud = researchMode.GetLongThrowPointCloudBuffer();
            
        if (pointCloud.Length > 0)
        {
            int pointCloudLength = pointCloud.Length / 3;
            Vector3[] pointCloudVector3 = new Vector3[pointCloudLength];
            for (int i = 0; i < pointCloudLength; i++)
            {
                //pointCloudVector3[i] = new Vector3(pointCloud[3 * i], (-pointCloud[3 * i + 1] + _cameraTransform.position.y), pointCloud[3 * i + 2]);
                pointCloudVector3[i] = new Vector3(pointCloud[3 * i], pointCloud[3 * i + 1], pointCloud[3 * i + 2]);
            }

            registrationManager.AppendToTarget(ref pointCloudVector3);
            //debugConsole.Println("Point cloud updated with " + pointCloudLength.ToString() + " points");
        }
        else
        {
            debugConsole.Println("No points");
        }
#endif
    }
}
