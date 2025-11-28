using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Meta.XR.Samples;
using Meta.XR;

public class DepthRaycast : MonoBehaviour
{
    public PointCloudRenderer cloud;
    public Transform rayOrigin;
    public float rayLength = 10f;
    public EnvironmentRaycastManager raycastManager;
    //public Transform raycastVisualizationNormal;
    public GameObject sphereGam;

    public int raysPerFrame = 10;
    public float maxRotationVariation = 20f;
    public List<Vector3> hitPoints = new List<Vector3>();
    public bool isScanning;

    private EnvironmentRaycastHitStatus currentEnvHitStatus;
    private GameObject sphereInstance;

    public void Start()
    {
        sphereInstance = Instantiate(sphereGam);
        sphereInstance.SetActive(false);
        isScanning = false;
    }


    public void Update()
    {
        if (isScanning)
        {
            VisualizeRaycast();
            ScanPoints();
        }
    }

    public void SetScanning(bool inScanning)
    {
        isScanning = inScanning;
        sphereInstance.SetActive(inScanning);
    }


    public void ResetPoints()
    {
        hitPoints.Clear();
    }


    private void ScanPoints()
    {
        for (int i = 0; i < raysPerFrame; i++)
        {
            Quaternion randomRotation = Quaternion.Euler(
                Random.Range(-maxRotationVariation, maxRotationVariation),
                Random.Range(-maxRotationVariation, maxRotationVariation),
                0f);
            var ray = new Ray(rayOrigin.position, randomRotation * rayOrigin.forward);
            if (CastEnviromentRaycast(ray, out var hit))
            {
                hitPoints.Add(hit.point);
            }
        }

        if (hitPoints.Count > 30)
        {
            Vector3[] arr = hitPoints.ToArray();
            cloud.AddPoints(ref arr);
            hitPoints.Clear();
        }
    }

    public void VisualizeRaycast()
    {
        var ray = new Ray(rayOrigin.position + rayOrigin.forward * 0.1f, rayOrigin.forward);
        Debug.DrawRay(rayOrigin.position, rayOrigin.forward * 2f, Color.green, 0.1f);
        bool hasHit = CastEnviromentRaycast(ray, out var hit) || hit.status == EnvironmentRaycastHitStatus.HitPointOccluded;
        bool hasNormal = hit.normalConfidence > 0f;

        //raycastVisualizationNormal.gameObject.SetActive(hasHit && hasNormal);
        if (hasHit)
        {
            sphereInstance.transform.position = hit.point;

            if (hasNormal)
            {
                //raycastVisualizationNormal.SetPositionAndRotation(hit.point, Quaternion.LookRotation(hit.normal));
            }
        }
    }

    private bool CastEnviromentRaycast(Ray ray, out EnvironmentRaycastHit envHit)
    {
        
        if (Physics.Raycast(ray, out var physicsHit))
        {
            envHit = new EnvironmentRaycastHit
            {
                status = EnvironmentRaycastHitStatus.Hit,
                point = physicsHit.point,
                normal = physicsHit.normal,
                normalConfidence = 1f
            };
            return true;
        }
        
        bool envHitResult = raycastManager.Raycast(ray, out envHit);
        currentEnvHitStatus = envHit.status;
        return envHitResult;
    }


}