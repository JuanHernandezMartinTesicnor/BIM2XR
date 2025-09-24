using Microsoft.MixedReality.Toolkit.UI;
using UnityEngine;

public class AddNote : MonoBehaviour
{
    [Header("Prefab de la nota")]
    public GameObject objectNotePrefab; // Se asigna en el Inspector (desde Assets/Prefabs)

    void Start()
    {
        // Conectar el evento OnClick del Interactable (MRTK)
        var interactable = GetComponent<Interactable>();
        if (interactable != null)
        {
            interactable.OnClick.AddListener(OnAddTextClicked);
        }
        else
        {
            Debug.LogError("[AddNote] Este botón no tiene Interactable (MRTK).");
        }
    }

    private void OnAddTextClicked()
    {
        // Buscar el padre ObjectUI (dos niveles hacia arriba en la jerarquía)
        Transform objectUITransform = transform.parent.parent;
        if (objectNotePrefab == null || objectUITransform == null)
        {
            Debug.LogError("[AddNote] Falta prefab o no se encontró ObjectUI.");
            return;
        }

        // Instanciar ObjectNote
        GameObject newNote = Instantiate(objectNotePrefab);

        // Posicionar 0.027 por debajo de ObjectUI
        Vector3 newPosition = objectUITransform.position;
        newPosition.y -= 0.027f;
        newNote.transform.position = newPosition;

        // Hacer que quede como hijo de ObjectUI
        newNote.transform.SetParent(objectUITransform, true);

        Debug.Log("[AddNote] ObjectNote instanciado en " + newPosition);
    }
}


