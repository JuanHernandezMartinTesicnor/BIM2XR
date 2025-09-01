using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class OpenCloseButtons : MonoBehaviour
{
    public List<GameObject> buttonToOpenClose;
    public bool isOpen = true;

    public void OpenClose()
    {
        isOpen = !isOpen;

        for (int i = 0; i < buttonToOpenClose.Count; i++)
        {
            buttonToOpenClose[i].SetActive(isOpen);
        }
    }
}
