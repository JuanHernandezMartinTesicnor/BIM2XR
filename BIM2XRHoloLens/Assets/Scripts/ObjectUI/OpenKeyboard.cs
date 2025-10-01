using Microsoft.MixedReality.Toolkit.Experimental.UI;
using TMPro;
using UnityEngine;

public class OpenKeyboard : MonoBehaviour
{
    [Header("Prefab de la nota")]
    public GameObject objectNotePrefab; // Asignar prefab desde Assets/Prefabs

    private TMP_Text noteText;
    private MixedRealityKeyboard keyboard;

    public void ShowKeyboard()
    {
        if (objectNotePrefab == null)
        {
            Debug.LogError("[OpenKeyboard] No se ha asignado objectNotePrefab.");
            return;
        }

        // 1. Instanciar siempre un nuevo ObjectNote
        Vector3 pos = transform.position;
        pos.y -= 0.027f; // Posicionar debajo del ObjectUI

        GameObject currentNote = Instantiate(objectNotePrefab, pos, transform.rotation);

        // Buscar TextMeshPro dentro de AddNoteToObject
        Transform addNote = currentNote.transform.Find("AddNoteToObject");
        if (addNote != null)
        {
            noteText = addNote.GetComponentInChildren<TextMeshPro>();
            if (noteText == null)
                Debug.LogWarning("[OpenKeyboard] No se encontró TextMeshPro dentro de AddNoteToObject.");
            else
                noteText.text = "Escribe un comentario..."; // Texto inicial
        }
        else
        {
            Debug.LogWarning("[OpenKeyboard] No se encontró AddNoteToObject en ObjectNote.");
        }

        // 2. Mostrar teclado
        if (keyboard == null)
            keyboard = gameObject.AddComponent<MixedRealityKeyboard>();

        keyboard.ShowKeyboard("Escribe un comentario...");
    }

    private void Update()
    {
        if (keyboard != null && noteText != null)
        {
            // Borrar texto inicial "Escribe un comentario..." si el usuario empieza a escribir
            if (noteText.text == "Escribe un comentario..." && !string.IsNullOrEmpty(keyboard.Text))
            {
                noteText.text = "";
            }

            noteText.text = keyboard.Text;
        }
    }
}




