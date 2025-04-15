using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public class ButtonsManager : MonoBehaviour
{
    public GameObject buttonsParent;
    public List<GameObject> buttons;
    public float zOffset = 0.05f;
    public float yOffset = 0.02f;
    public float xRotation = 10.0f;

    private bool buttonHiglighted = false;
    private float originalYPos = 0.0f;

    public void Start()
    {
        originalYPos = buttons[0].transform.localPosition.y;
    }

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
        slideButtonsToMiddle(chosenButton);

        foreach (GameObject btn in buttons)
        {
            if (btn != chosenButton)
            {
                btn.transform.position += btn.transform.forward * zOffset;
                btn.transform.position += btn.transform.up * -yOffset;
                btn.GetComponent<BoxCollider>().enabled = false;
                btn.transform.eulerAngles -= new Vector3(xRotation, 0, 0);
            }
        }
    }

    public void ResetButtons(GameObject chosenButton)
    {
        resetButtonsToOriginalPosition(chosenButton);

        foreach (GameObject btn in buttons)
        {
            if (btn != chosenButton)
            {
                Vector3 btnPos = btn.transform.localPosition;
                btnPos.y = originalYPos;
                btnPos.z = 0;
                btn.transform.localPosition = btnPos;
                btn.GetComponent<BoxCollider>().enabled = true;
                btn.transform.eulerAngles += new Vector3(xRotation, 0, 0);
            }
        }
    }


    private void slideButtonsToMiddle(GameObject chosenButton)
    {
        Vector3 paretnsPos = buttonsParent.transform.position;
        Vector3 chosenButtonPos = chosenButton.transform.position;
        Vector3 offset = chosenButtonPos - paretnsPos;
        offset.y = 0;
        buttonsParent.transform.position -= offset;
    }

    private void resetButtonsToOriginalPosition(GameObject chosenButton)
    {
        Vector3 paretnsPos = buttonsParent.transform.position;
        Vector3 chosenButtonPos = chosenButton.transform.position;
        Vector3 offset = chosenButtonPos - paretnsPos;
        offset.y = 0;
        buttonsParent.transform.position += offset;
    }
}
