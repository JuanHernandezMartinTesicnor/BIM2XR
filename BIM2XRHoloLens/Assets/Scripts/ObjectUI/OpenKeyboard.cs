using Microsoft.MixedReality.Toolkit.Experimental.UI;
using Microsoft.MixedReality.Toolkit.UI; // Para usar Interactable
using TMPro;
using UnityEngine;

public class OpenKeyboard : MonoBehaviour
{
    [Header("Prefab de la nota")]
    public GameObject objectNotePrefab; // Asignar prefab desde Assets/Prefabs

    private TMP_Text noteText; // Texto actualmente activo
    private MixedRealityKeyboard keyboard;

    public void ShowKeyboard()
    {
        if (objectNotePrefab == null)
        {
            Debug.LogError("[OpenKeyboard] No se ha asignado objectNotePrefab.");
            return;
        }

        // 1. Instanciar siempre un nuevo ObjectNote debajo del ObjectUI
        Vector3 pos = transform.position;
        pos.y -= 0.027f;
        GameObject currentNote = Instantiate(objectNotePrefab, pos, transform.rotation);
                
    }    
}








