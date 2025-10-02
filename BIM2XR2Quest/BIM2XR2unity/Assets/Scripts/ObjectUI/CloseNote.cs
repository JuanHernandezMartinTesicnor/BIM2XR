using UnityEngine;

public class CloseNote : MonoBehaviour
{
    private void OnCloseClicked()
    {
        Debug.Log("[CloseNote] Pulsado bot�n CloseText (MRTK). Ocultando ObjectNote.");
        if (transform.parent != null)
        {
            transform.parent.gameObject.SetActive(false);
        }
    }
}


