using System.Collections;
using System.Collections.Generic;
using UnityEngine;
//Controla las acciones que ocurren al pulsar el botón Rot.Antihoraria.
public class DecreaseAngle : MonoBehaviour
{
    public GameObject cube;
    public float rotationIncrement = -0.5f; // Incremento de rotación en grados

    // Método que se llama cuando se presiona el botón
    public void RotateCubeByOneDegreeLess()
    {
        // Rotar el cubo en el eje Y
        cube.transform.Rotate(0, rotationIncrement, 0);
    }
}
