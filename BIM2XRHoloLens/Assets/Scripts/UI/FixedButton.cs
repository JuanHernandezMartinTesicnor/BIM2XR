using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FixedButton : MonoBehaviour
{
    public GameObject arCamera; // Asigna aquí tu ARCamera
    public Vector3 relativePosition; // Posición relativa fija

    void Update()
    {
        Vector3 fixedPosition = arCamera.transform.position + arCamera.transform.TransformVector(relativePosition);
        transform.position = fixedPosition;
        transform.rotation = arCamera.transform.rotation;
    }
}
