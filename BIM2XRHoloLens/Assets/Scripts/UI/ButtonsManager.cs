using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ButtonsManager : MonoBehaviour
{
    public GameObject buttonsParent;
    public List<GameObject> buttons;
    public float zOffset = 0.05f;
    public float yOffset = 0.02f;
    public float xRotation = 10.0f;

    private bool buttonHiglighted = false;

    public void ToggleButtons()
    {
        buttonsParent.SetActive(!buttonsParent.activeSelf);
    }

    public void ToggleHighlightButton(GameObject chosenButton)
    {
        if (!buttonHiglighted)
        {
            HiglightButton(chosenButton);
        }
        else
        {
            ResetButtons(chosenButton);
        }
        buttonHiglighted = !buttonHiglighted;
    }

    public void HiglightButton(GameObject chosenButton)
    {
        //move buttonsParent so the chosenButton is in the middle of the screen
        Vector3 paretnsPos = buttonsParent.transform.position;
        Vector3 chosenButtonPos = chosenButton.transform.position;
        float xOffset = chosenButtonPos.x - paretnsPos.x;
        buttonsParent.transform.position += new Vector3(-xOffset, 0, 0);

        foreach (GameObject btn in buttons)
        {
            if (btn != chosenButton)
            {
                btn.transform.position += new Vector3(0, -yOffset, zOffset);
                btn.GetComponent<BoxCollider>().enabled = false;
                btn.transform.eulerAngles -= new Vector3(xRotation, 0, 0);
            }
        }
    }

    public void ResetButtons(GameObject chosenButton)
    {
        //reset the buttons to their original position
        Vector3 paretnsPos = buttonsParent.transform.position;
        Vector3 chosenButtonPos = chosenButton.transform.position;
        float xOffset = chosenButtonPos.x - paretnsPos.x;
        buttonsParent.transform.position += new Vector3(xOffset, 0, 0);

        foreach (GameObject btn in buttons)
        {
            if (btn != chosenButton)
            {
                btn.transform.position -= new Vector3(0, -yOffset, zOffset);
                btn.GetComponent<BoxCollider>().enabled = true;
                btn.transform.eulerAngles += new Vector3(xRotation, 0, 0);
            }
        }
    }
}
