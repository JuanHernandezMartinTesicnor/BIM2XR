using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Meta.XR;


public class QuestCloudUpdater : MonoBehaviour
{
    public EnvironmentRaycastManager raycastManager;
    public Transform rayOrigin;
    public int raysPerFrame = 10;
    public float maxRotationVariation = 20f;

    private EnvironmentRaycastHitStatus currentEnvHitStatus;

    public Vector3[] GetNewPoints()
    {
        Vector3[] newPoints = new Vector3[raysPerFrame];
        for (int i = 0; i < raysPerFrame; i++)
        {
            Quaternion randomRotation = Quaternion.Euler(
                Random.Range(-maxRotationVariation, maxRotationVariation),
                Random.Range(-maxRotationVariation, maxRotationVariation),
                0f);
            var ray = new Ray(rayOrigin.position, randomRotation * rayOrigin.forward);
            if (CastEnviromentRaycast(ray, out var hit))
            {
                newPoints[i] = hit.point;
            }
        }
        return newPoints;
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

