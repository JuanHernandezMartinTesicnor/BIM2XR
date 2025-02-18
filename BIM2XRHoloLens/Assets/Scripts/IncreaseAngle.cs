using UnityEngine;
using UnityEngine.UI; // Importar Unity UI para usar Text
//Controla las acciones que ocurren al pulsar el botón Rot.Horaria.
public class IncreaseAngle : MonoBehaviour
{
    public GameObject cube; 
    public float rotationIncrement = 0.5f; // Incremento de rotación en grados

    // Método que se llama cuando se presiona el botón
    public void RotateCubeByOneDegree()
    {
        // Rotar el cubo en el eje Y
        cube.transform.Rotate(0, rotationIncrement, 0);
    }
}


