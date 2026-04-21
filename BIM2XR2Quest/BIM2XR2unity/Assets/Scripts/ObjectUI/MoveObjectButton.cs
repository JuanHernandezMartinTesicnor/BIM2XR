using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MoveObjectButton : MonoBehaviour
{
    public GameObject InteractableObject;
    private ButtonElements buttonElements;
    private MovablePart movablePart;

    private void Start()
    {
        buttonElements = GetComponent<ButtonElements>();
        movablePart = InteractableObject.GetComponent<MovablePart>();
    }

    public void DisableMovement()
    {
        if(InteractableObject.activeSelf)
        {
            movablePart.RestoreParent();
        }

        InteractableObject.SetActive(false);
        buttonElements.togleIndicator.SetActive(false);
    }

    public void ToogleeMoveObject()
    {
        if(InteractableObject.activeSelf)
        {
            movablePart.RestoreParent();
        }

        InteractableObject.SetActive(!InteractableObject.activeSelf);
        buttonElements.togleIndicator.SetActive(InteractableObject.activeSelf);
    }
}
