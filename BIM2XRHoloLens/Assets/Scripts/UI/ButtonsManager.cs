using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public class ButtonsManager : MonoBehaviour
{
    public GameObject buttonsParent;
    public List<GameObject> buttons;
    public List<bool> toBeDeactivatedUntilRoomChoosed;
    public GameObject serverText;
    public float zOffset = 0.05f;
    public float yOffset = 0.02f;
    public float xRotation = 10.0f;
    public float animTime = 0.1f;

    private bool buttonHiglighted = false;
    private float originalYPos = 0.0f;
    private bool dataReceived = false;
    [HideInInspector]
    public bool roomChoosed;

    public void Start()
    {
        originalYPos = buttons[0].transform.localPosition.y;
        DeactivateButtons();
    }

    public void ToggleButtons()
    {
        if (!dataReceived)
        {
            serverText.SetActive(!serverText.activeSelf);
            return;
        }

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
                //btn.transform.position += btn.transform.forward * zOffset;
                //btn.transform.position += btn.transform.up * -yOffset;
                //do it with Dotween instead
                Vector3 btnPos = btn.transform.localPosition;
                btnPos.y = originalYPos - yOffset;
                btnPos.z = zOffset;
                //btn.transform.localPosition = btnPos;
                btn.transform.DOLocalMove(btnPos, animTime).SetEase(Ease.OutBack);
                btn.GetComponent<BoxCollider>().enabled = false;
                //btn.transform.eulerAngles -= new Vector3(xRotation, 0, 0);
                btn.transform.DOLocalRotate(new Vector3(-xRotation, 0, 0), animTime).SetEase(Ease.OutBack);
            }
            else
            {
                btn.GetComponent<BoxCollider>().enabled = false;
                StartCoroutine(ReEnableChosenButtonColider(btn));
            }
        }
    }

    private IEnumerator ReEnableChosenButtonColider(GameObject chosenButton)
    {
        chosenButton.GetComponent<BoxCollider>().enabled = true;
        yield return new WaitForSeconds(animTime);
    }

    public void ResetButtons(GameObject chosenButton)
    {
        resetButtonsToOriginalPosition(chosenButton);

        foreach (GameObject btn in buttons)
        {
            if (btn != chosenButton)
            {
                if (toBeDeactivatedUntilRoomChoosed[buttons.IndexOf(btn)] && !roomChoosed)
                {
                    continue;
                }
                Vector3 btnPos = btn.transform.localPosition;
                btnPos.y = originalYPos;
                btnPos.z = 0;
                //btn.transform.localPosition = btnPos;
                btn.transform.DOLocalMove(btnPos, animTime).SetEase(Ease.OutBack);
                btn.GetComponent<BoxCollider>().enabled = true;
                //btn.transform.eulerAngles += new Vector3(xRotation, 0, 0);
                btn.transform.DOLocalRotate(new Vector3(0, 0, 0), animTime).SetEase(Ease.OutBack);
            }
        }
    }

    public void ResetButtons()
    {
        foreach (GameObject btn in buttons)
        {
            if (toBeDeactivatedUntilRoomChoosed[buttons.IndexOf(btn)] && !roomChoosed)
            {
                continue;
            }
            Vector3 btnPos = btn.transform.localPosition;
            btnPos.y = originalYPos;
            btnPos.z = 0;
            //btn.transform.localPosition = btnPos;
            btn.transform.DOLocalMove(btnPos, animTime).SetEase(Ease.OutBack);
            btn.GetComponent<BoxCollider>().enabled = true;
            //btn.transform.eulerAngles += new Vector3(xRotation, 0, 0);
            btn.transform.DOLocalRotate(new Vector3(0, 0, 0), animTime).SetEase(Ease.OutBack);
        }
    }


    private void slideButtonsToMiddle(GameObject chosenButton)
    {
        Vector3 paretnsPos = buttonsParent.transform.position;
        Vector3 chosenButtonPos = chosenButton.transform.position;
        Vector3 offset = chosenButtonPos - paretnsPos;
        offset.y = 0;
        //buttonsParent.transform.position -= offset;
        buttonsParent.transform.DOMove(buttonsParent.transform.position - offset, animTime).SetEase(Ease.OutBack);
    }

    private void resetButtonsToOriginalPosition(GameObject chosenButton)
    {
        Vector3 paretnsPos = buttonsParent.transform.position;
        Vector3 chosenButtonPos = chosenButton.transform.position;
        Vector3 offset = chosenButtonPos - paretnsPos;
        offset.y = 0;
        //buttonsParent.transform.position += offset;
        buttonsParent.transform.DOMove(buttonsParent.transform.position + offset, animTime).SetEase(Ease.OutBack);
    }

    public void DeactivateButtons()
    {
        buttonsParent.SetActive(false);
        buttonHiglighted = false;
        foreach (GameObject btn in buttons)
        {
            Vector3 btnPos = btn.transform.localPosition;
            btnPos.y = originalYPos - yOffset;
            btnPos.z = zOffset;
            //btn.transform.localPosition = btnPos;
            btn.transform.DOLocalMove(btnPos, animTime).SetEase(Ease.OutBack);
            btn.GetComponent<BoxCollider>().enabled = false;
            //btn.transform.eulerAngles -= new Vector3(xRotation, 0, 0);
            btn.transform.DOLocalRotate(new Vector3(-xRotation, 0, 0), animTime).SetEase(Ease.OutBack);
        }
    }

    public void DataReceived()
    {
        dataReceived = true;
        serverText.SetActive(false);
        buttonsParent.SetActive(true);
        ResetButtons();
    }
}
