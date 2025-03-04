using System.Collections;
using System.Collections.Generic;
using UnityEngine;
//Controla las acciones que ocurren al pulsar el botón Posicionamiento.
public class PosicionamientoButton : MonoBehaviour
{
    public GameObject[] buttonsToShow; // Array con los botones que se mostrarán en la primera pulsación
    public GameObject[] buttonsToHide; // Array con los botones que se ocultarán en la segunda pulsación

    private bool isFirstClick = true; // Bandera para rastrear si es la primera o segunda pulsación

    // Método que se llama cuando se presiona el botón
    public void ToggleButtons()
    {
        if (isFirstClick)
        {
            // Primera pulsación: mostrar los botones
            foreach (GameObject button in buttonsToShow)
            {
                button.SetActive(true); // Muestra cada botón en el array
            }
        }
        else
        {
            // Segunda pulsación: ocultar los botones
            foreach (GameObject button in buttonsToHide)
            {
                button.SetActive(false); // Oculta cada botón en el array
            }
        }

        // Cambiar el estado de la bandera para la siguiente pulsación
        isFirstClick = !isFirstClick;
    }
}
