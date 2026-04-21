using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MovablePart : MonoBehaviour
{
    public InteractionButton interactionButton;
    private GameObject originalParent;

    public void OnEnable()
    {
        //transform.localPosition = Vector3.zero;
        //transform.localRotation = Quaternion.identity;
        GameObject objectInteracted = interactionButton.objectInteracted;
        //make the part a child of the object interacted
        if (objectInteracted != null)
        {
            originalParent = objectInteracted.transform.parent.gameObject;
            objectInteracted.transform.SetParent(transform);
        }
    }

    public void RestoreParent()
    {
        interactionButton.objectInteracted.transform.SetParent(originalParent.transform);
    }
}
