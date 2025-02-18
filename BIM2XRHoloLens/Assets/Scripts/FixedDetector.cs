using UnityEngine;
//Mantiene en una posición fija el holograma del QR.
public class FixedDetector : MonoBehaviour
{
    public GameObject arCamera; // Asigna aquí tu ARCamera
    public Vector3 relativePosition = new Vector3(0, 0, 0.8f); // Posición relativa fija

    void Update()
    {
        Vector3 fixedPosition = arCamera.transform.position + arCamera.transform.TransformVector(relativePosition);
        transform.position = fixedPosition;
        transform.rotation = arCamera.transform.rotation;
    }
}
