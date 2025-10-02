using Microsoft.MixedReality.Toolkit.Experimental.UI;
using Microsoft.MixedReality.Toolkit.UI;
using TMPro;
using UnityEngine;

public class WriteMessage : MonoBehaviour
{
    [Tooltip("Texto marcador que se borrará en el primer click.")]
    public string placeholder = "Escribe un comentario...";

    private TMP_Text inputField;
    private MixedRealityKeyboard keyboard;

    // Esta función la llamas directamente desde el botón (OnClick en el Inspector)
    public void OnNoteClicked()
    {
        // 1) Buscar el AddNoteToObject
        Transform addNote = transform.Find("AddNoteToObject");
        if (addNote == null)
        {
            Debug.LogError("[WriteMessage] No se encontró AddNoteToObject en el prefab.");
            return;
        }

        // 2) Buscar el TMP_Text en AddNoteToObject/IconAndText/TextMeshPro
        Transform textTransform = addNote.Find("IconAndText/TextMeshPro");
        if (textTransform != null)
        {
            inputField = textTransform.GetComponent<TMP_Text>();
        }

        if (inputField == null)
        {
            Debug.LogError("[WriteMessage] No se encontró TMP_Text en la ruta AddNoteToObject/IconAndText/TextMeshPro.");
            return;
        }

        // 3) Borrar placeholder si es la primera vez
        if (inputField.text == placeholder)
        {
            inputField.text = "";
            Debug.Log("[WriteMessage] Placeholder borrado.");
        }

        // 4) Mostrar el teclado nativo
        if (keyboard == null)
        {
            keyboard = gameObject.AddComponent<MixedRealityKeyboard>();
        }

        keyboard.ShowKeyboard(inputField.text);
    }

    void Update()
    {
        // Mientras el teclado esté abierto, actualizamos el texto
        if (keyboard != null && inputField != null)
        {
            inputField.text = keyboard.Text;
        }
    }
}
