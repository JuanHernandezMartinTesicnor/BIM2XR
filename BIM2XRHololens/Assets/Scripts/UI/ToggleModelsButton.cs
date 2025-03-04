using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

public class ToggleModelsButton : MonoBehaviour
{
    private GameObject model1; // Referencia al modelo "Fase 1"
    private GameObject model2; // Referencia al modelo "Fase 2"

    // Método que se llama cuando se presiona el botón
    public void ShowFase1AndHideFase2()
    {
        // Buscar los hijos llamados "Fase 1" y "Fase 2" en tiempo de ejecución
        if (model1 == null || model2 == null)
        {
            model1 = transform.Find("Fase 1")?.gameObject;
            model2 = transform.Find("Fase 2")?.gameObject;
        }

        if (model1 != null && model2 != null)
        {
            // Siempre mostrar "Fase 1" y ocultar "Fase 2"
            model1.SetActive(true);  // Muestra "Fase 1"
            model2.SetActive(false); // Oculta "Fase 2"
        }
        else
        {
            UnityEngine.Debug.LogError("No se encontraron los modelos 'Fase 1' o 'Fase 2'.");
        }
    }
}
