using Microsoft.MixedReality.Toolkit.Experimental.UI;
using Microsoft.MixedReality.Toolkit.UI;
using TMPro;
using UnityEngine;

public class WriteMessage : MonoBehaviour
{
    private TMP_Text noteText;
    private MixedRealityKeyboard keyboard;
    private bool firstClick = true;

    void Awake()
    {
        // 1. Buscar el TMP_Text dentro de AddNoteToObject/IconAndText
        Transform textTransform = transform.Find("AddNoteToObject/IconAndText/TextMeshPro");
        if (textTransform != null)
        {
            noteText = textTransform.GetComponent<TMP_Text>();
            if (noteText == null)
                Debug.LogWarning("[WriteMessage] No se encontró TMP_Text en IconAndText/TextMeshPro");
        }
        else
        {
            Debug.LogWarning("[WriteMessage] No se encontró la ruta AddNoteToObject/IconAndText/TextMeshPro");
        }

        // 2. Configurar Interactable para abrir teclado al pulsar AddNoteToObject
        Transform addNoteTransform = transform.Find("AddNoteToObject");
        if (addNoteTransform != null)
        {
            var interactable = addNoteTransform.GetComponent<Interactable>();
            if (interactable != null)
            {
                interactable.OnClick.AddListener(OnAddNoteClicked);
            }
            else
            {
                Debug.LogWarning("[WriteMessage] No se encontró Interactable en AddNoteToObject");
            }
        }
        else
        {
            Debug.LogWarning("[WriteMessage] No se encontró AddNoteToObject");
        }
    }

    private void OnAddNoteClicked()
    {
        if (noteText == null) return;

        // 3. Borrar texto inicial si es la primera vez
        if (firstClick)
        {
            noteText.text = "";
            firstClick = false;
        }

        // 4. Abrir teclado si no está activo
        if (keyboard == null)
        {
            keyboard = gameObject.AddComponent<MixedRealityKeyboard>();
        }

        // Mostrar teclado con el texto actual, sin borrar nada
        keyboard.ShowKeyboard(noteText.text);
    }

    void Update()
    {
        if (keyboard != null && noteText != null)
        {
            // 5. Actualizar en tiempo real mientras se escribe
            noteText.text = keyboard.Text;
        }
    }
}


