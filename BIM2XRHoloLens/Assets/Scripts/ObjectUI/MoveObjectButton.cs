using System.Collections;
using System.Collections.Generic;
using Microsoft.MixedReality.Toolkit.UI;
using UnityEngine;

public class MoveObjectButton : MonoBehaviour
{
    public InteractionButton interactionButton;
    private bool isMoving = false;
    public GameObject leftSphere;
    public GameObject rightSphere;

    public void ToggleMoveObject()
    {
        ObjectManipulator objectMover = interactionButton.objectInteracted.GetComponent<ObjectManipulator>();
        if (objectMover == null)
        {
            interactionButton.objectInteracted.AddComponent<ObjectManipulator>();
            objectMover = interactionButton.objectInteracted.GetComponent<ObjectManipulator>();
        }

        if (!isMoving)
        {
            objectMover.enabled = true;
            isMoving = true;
            leftSphere.SetActive(false);
            rightSphere.SetActive(false);
        }
        else
        {
            objectMover.enabled = false;
            isMoving = false;
            leftSphere.SetActive(true);
            rightSphere.SetActive(true);
        }
    }


    public void DisableMovement()
    {
        if (interactionButton.objectInteracted != null)
        {
            ObjectManipulator objectMover = interactionButton.objectInteracted.GetComponent<ObjectManipulator>();
            if (objectMover != null)
            {
                objectMover.enabled = false;
            }
        }
        isMoving = false;
        leftSphere.SetActive(true);
        rightSphere.SetActive(true);
    }
}
