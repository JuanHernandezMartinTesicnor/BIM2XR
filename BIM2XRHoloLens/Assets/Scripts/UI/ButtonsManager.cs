using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public class ButtonsManager : MonoBehaviour
{
    public Material activeButtonMaterial;
    public Material inactiveButtonMaterial;
    public GameObject buttonsParent;
    public List<GameObject> buttons;
    public List<bool> toBeDeactivatedUntilRoomChoosed;
    public float zOffset = 0.05f;
    public float yOffset = 0.02f;
    public float xRotation = 10.0f;
    public float animTime = 0.1f;

    [HideInInspector]
    public bool buttonHiglighted = false;
    private float buttonOriginalYPos = 0.0f;
    private float butonRelOriginalYPos = 0.0f;

    public ButtonsManager parentButtonsManager;

    public bool deactivateOnAwake = true;
    public bool horizontalMoment = true;

    private string buttonText = "";

    // FIXME: Fix rapido. Habr�a que hacerlo bien para que no sea tan sucio
    [HideInInspector]
    public bool roomChoosed
    {
        get
        {
            return RoomChosed.Chosed;
        }
        set
        {
            RoomChosed.Chosed = value;
        }
    }

    public void Awake()
    {
        if (!deactivateOnAwake) { return; }
        roomChoosed = false;
        buttonOriginalYPos = buttons[0].transform.localPosition.y;
        butonRelOriginalYPos = buttonsParent.transform.localPosition.y;
        DeactivateButtons();
    }

    public void ToggleButtons()
    {

        if (!buttonsParent.activeSelf)
        {
            buttonsParent.SetActive(true);
            ResetButtons();
        }
        else
        {
            TurnOffButtons();
            StartCoroutine(DeactivateButtonParent());
        }
    }

    public void ToggleHighlightButton(GameObject chosenButton)
    {
        if (!buttonHiglighted)
        {
            ChooseButton(chosenButton);
            if (parentButtonsManager != null)
            {
                parentButtonsManager.HiglightButton(this.gameObject, false);
            }
        }
        else
        {
            if (parentButtonsManager != null)
            {
                parentButtonsManager.HiglightButton(this.gameObject, true);
            }
            ResetButtons(chosenButton);
        }
        buttonHiglighted = !buttonHiglighted;
    }


    public void ChooseButton(GameObject chosenButton)
    {
        if (horizontalMoment)
        {
            SlideButtons(chosenButton);
        }

        buttonText = chosenButton.GetComponent<ReferenceToBackPlate>().buttonText.text;
        chosenButton.GetComponent<ReferenceToBackPlate>().buttonText.text = "Volver";

        foreach (GameObject btn in buttons)
        {
            if (btn != chosenButton)
            {
                HiglightButton(btn, false);
            }
            else
            {
                if (toBeDeactivatedUntilRoomChoosed[buttons.IndexOf(btn)] && !roomChoosed)
                {
                    continue;
                }
                btn.GetComponent<BoxCollider>().enabled = false;
                ReEnableChosenButtonColider(btn);
            }
        }
    }

    private void ReEnableChosenButtonColider(GameObject chosenButton)
    {

        //yield return new WaitForSeconds(animTime);
        //chosenButton.GetComponent<BoxCollider>().enabled = true;
        //do it with dotweee oncomplete
        chosenButton.transform.DOLocalMove(chosenButton.transform.localPosition, animTime).SetEase(Ease.OutBack).OnComplete(() =>
        {
            chosenButton.GetComponent<BoxCollider>().enabled = true;
        });
    }

    private IEnumerator DeactivateButtonParent()
    {
        yield return new WaitForSeconds(animTime);
        DeactivateButtons();
    }

    public void ResetButtons(GameObject chosenButton)
    {
        if (horizontalMoment)
        {
            SlideButtons(chosenButton, false);
        }

        chosenButton.GetComponent<ReferenceToBackPlate>().buttonText.text = buttonText;
        
        foreach (GameObject btn in buttons)
        {
            btn.GetComponent<BoxCollider>().enabled = false;

            if (toBeDeactivatedUntilRoomChoosed[buttons.IndexOf(btn)] && !roomChoosed)
            {
                btn.gameObject.SetActive(true);
                continue;
            }

            ReEnableChosenButtonColider(btn);
            if (btn != chosenButton)
            {

                HiglightButton(btn);
            }
        }
    }

    public void ResetButtons()
    {
        foreach (GameObject btn in buttons)
        {
            btn.gameObject.SetActive(true);
            if (toBeDeactivatedUntilRoomChoosed[buttons.IndexOf(btn)] && !roomChoosed)
            {
                continue;
            }
            HiglightButton(btn);
        }
    }

    public void TurnOffButtons()
    {
        foreach (GameObject btn in buttons)
        {
            btn.gameObject.SetActive(true);
            if (toBeDeactivatedUntilRoomChoosed[buttons.IndexOf(btn)] && !roomChoosed)
            {
                continue;
            }
            HiglightButton(btn, false);
        }
    }


    private void SlideButtons(GameObject chosenButton, bool slideIn = true)
    {
        if (slideIn)
        {
            //Vector3 paretnsPos = buttonsParent.transform.localPosition;
            Vector3 offset = chosenButton.transform.localPosition;
            //Vector3 offset = chosenButtonPos - paretnsPos;
            offset.z = 0;
            offset.y = -butonRelOriginalYPos;
            buttonsParent.transform.DOLocalMove(-offset, animTime).SetEase(Ease.OutBack);
        }
        else
        {
            Vector3 newButtParentPos = Vector3.zero;
            newButtParentPos.y = butonRelOriginalYPos;
            buttonsParent.transform.DOLocalMove(newButtParentPos, animTime).SetEase(Ease.OutBack);
        }
    }

    public void DeactivateButtons()
    {
        buttonsParent.SetActive(false);
        buttonHiglighted = false;
        foreach (GameObject btn in buttons)
        {
            HiglightButton(btn, false);
        }
    }

    public void HiglightButton(GameObject btn, bool highlight = true)
    {
        
        if (highlight)
        {
            btn.gameObject.SetActive(true);
        }

        Vector3 btnPos = btn.transform.localPosition;
        btn.GetComponent<BoxCollider>().enabled = highlight;
        int toHiglithAsInt = highlight ? 0 : 1;
        btnPos.y = buttonOriginalYPos - yOffset * toHiglithAsInt;
        btnPos.z = zOffset * toHiglithAsInt;
        btn.transform.DOLocalRotate(new Vector3(-xRotation * toHiglithAsInt, 0, 0), animTime).SetEase(Ease.OutBack);
        btn.transform.DOLocalMove(btnPos, animTime).SetEase(Ease.OutBack).OnComplete(() =>
        {
            btn.SetActive(highlight);
        });

        Renderer backPlateRenderer = btn.GetComponent<ReferenceToBackPlate>()?.backPlateRenderer;
        if (backPlateRenderer != null)
        {
            backPlateRenderer.material = highlight ? activeButtonMaterial : inactiveButtonMaterial;
        }
    }
}
