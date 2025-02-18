using UnityEngine;
using UnityEngine.SceneManagement;

public class OriginManager : MonoBehaviour
{
    public string nombreEscena; // Nombre de la segunda escena  

    private void Start()
    {
        Invoke("ObtenerYGuardarPosicionB", 1.5f); // Llama a la función después de 5 segundos  
    }

    private void ObtenerYGuardarPosicionB()
    {
        // Obtener la posición del punto B (posición de la cámara cuando se detecta el QR)
        Vector3 puntoB = Camera.main.transform.position;

        // Guardar la posición del punto B para usarla en la escena 2
        PlayerPrefs.SetFloat("PuntoBX", puntoB.x);
        PlayerPrefs.SetFloat("PuntoBY", puntoB.y);
        PlayerPrefs.SetFloat("PuntoBZ", puntoB.z);


        // Obtener la rotación del punto B (rotación de la cámara)
        Vector3 rotacionB = Camera.main.transform.eulerAngles;

        // Guardar la rotación del punto B
        PlayerPrefs.SetFloat("RotacionBX", rotacionB.x);
        PlayerPrefs.SetFloat("RotacionBY", rotacionB.y);
        PlayerPrefs.SetFloat("RotacionBZ", rotacionB.z);


        // Ahora carga la escena 2
        SceneManager.LoadScene(nombreEscena);
    }
}


