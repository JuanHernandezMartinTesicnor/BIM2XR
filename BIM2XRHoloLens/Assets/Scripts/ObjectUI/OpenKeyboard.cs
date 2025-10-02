using Microsoft.MixedReality.Toolkit.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class OpenKeyboard : MonoBehaviour
{
    public GameObject objectNotePrefab; // Asignar prefab desde Assets/Prefabs
    private GameObject currentNoteInstance = null;
    private bool toggle = true; // Alternador de pulsaciones
  
    public void ShowKeyboard()
    { 
        if (toggle)
        {        
           Vector3 pos = transform.position;
           pos.y -= 0.027f;
           currentNoteInstance = Instantiate(objectNotePrefab, pos, transform.rotation);
           
           toggle = !toggle; // Cambiar de estado en cada click

        }
        else
        {
            toggle = !toggle; // Cambiar de estado en cada click
        }
    }
}