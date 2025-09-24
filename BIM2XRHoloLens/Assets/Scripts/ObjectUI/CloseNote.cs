using Microsoft.MixedReality.Toolkit.UI;
using UnityEngine;

public class CloseNote : MonoBehaviour
{
    void Start()
    {
        var interactable = GetComponent<Interactable>();
        if (interactable != null)
        {
            interactable.OnClick.AddListener(OnCloseClicked);
        }
        else
        {
            Debug.LogError("[CloseNote] El botón no tiene Interactable.");
        }
    }

    private void OnCloseClicked()
    {
        Debug.Log("[CloseNote] Pulsado botón CloseText (MRTK). Ocultando ObjectNote.");
        if (transform.parent != null)
        {
            transform.parent.gameObject.SetActive(false);
        }
    }
}


