using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EliminateObject : MonoBehaviour
{
    public InteractionButton interactionButton;

    public void OnMouseDown()
    {
        interactionButton.objectInteracted.GetComponent<Renderer>().enabled = false;
        interactionButton.objectInteracted.GetComponent<Collider>().enabled = false;
        interactionButton.InteractWithObject(interactionButton.objectInteracted, Vector3.zero);
    }
}
