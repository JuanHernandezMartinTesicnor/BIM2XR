using System.Collections;
using System.Collections.Generic;
using Oculus.Interaction;
using UnityEngine;

public class OpenCloseUI : MonoBehaviour
{
    public List<GameObject> buttonToOpenClose;
    public bool isOpen = true;
    private List<bool> previousStates;
    private PokeInteractable pokeInteractable;

    public void Start()
    {
        // Initialize the previous states if not already done
        previousStates = new List<bool>();
        foreach (GameObject button in buttonToOpenClose)
        {
            previousStates.Add(button.activeSelf);
        }

        pokeInteractable = GetComponent<PokeInteractable>();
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

        // Disable the poke interactable temporarily to avoid multiple toggles
        pokeInteractable.enabled = false;
        StartCoroutine(ReEnableChosenButtonColider(gameObject));
    }



    private IEnumerator ReEnableChosenButtonColider(GameObject chosenButton)
    {
        yield return new WaitForSeconds(0.2f);
        chosenButton.GetComponent<PokeInteractable>().enabled = true;
    }
}
