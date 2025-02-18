using System.Collections;
using System.Collections.Generic;
using UnityEngine;
//Controla las acciones que ocurren al pulsar el botón Adelante.
public class MovAdelante : MonoBehaviour
{
    public GameObject cube; 
    public float moveIncrement = 0.05f; // Incremento de movimiento en unidades

    // Método que se llama cuando se presiona el botón
    public void MoveCubeForwardByIncrement()
    {
        // Mover el cubo hacia adelante en el eje Z
        cube.transform.Translate(0, 0, moveIncrement);
    }
}
