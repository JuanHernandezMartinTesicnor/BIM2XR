using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class OpenCloseButton : MonoBehaviour
{
    public List<GameObject> buttonToOpenClose;
    public bool isOpen = true;
    private List<bool> previousStates;

    public void Start()
    {
        // Initialize the previous states if not already done
        previousStates = new List<bool>();
        foreach (GameObject button in buttonToOpenClose)
        {
            previousStates.Add(button.activeSelf);
        }
    }

    public void OpenCloseButtons()
    {
        if (isOpen)
        {
            previousStates = new List<bool>();
            foreach (GameObject button in buttonToOpenClose)
            {
                previousStates.Add(button.activeSelf);
            }

            for (int i = 0; i < buttonToOpenClose.Count; i++)
            {
                buttonToOpenClose[i].SetActive(false);
            }
        }
        else
        {
            for (int i = 0; i < buttonToOpenClose.Count; i++)
            {
                buttonToOpenClose[i].SetActive(previousStates[i]);
            }
        }

        isOpen = !isOpen;
    }
}
