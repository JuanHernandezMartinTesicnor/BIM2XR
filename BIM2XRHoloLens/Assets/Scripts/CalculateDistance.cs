using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class CalculateDistance : MonoBehaviour
{
    public TextMeshPro distanceText;
    public float raycastDistance = 10f;

    public void Update()
    {
        Vector3 raycastOrigin = transform.position;
        Vector3 raycastDirection = transform.forward;
        RaycastHit hit;
        if (Physics.Raycast(raycastOrigin, raycastDirection, out hit, raycastDistance))
        {
            float distance = hit.distance;
            distanceText.text = distance.ToString("F2") + " m";
        }
        else
        {
            distanceText.text = "---";
        } 
    }
}
