using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SphereInterator : MonoBehaviour
{
    public InteractionButton interactionButton;
    public Transform indexPos;
    public string interactableLayer;

    private Rigidbody rb;

    public bool isInteractionActive = false;

    public void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    public void FixedUpdate()
    {
        rb.MovePosition(indexPos.position);
    }

    public void OnTriggerEnter(Collider other)
    {
        if (!isInteractionActive)
        {
            return;
        }
        if( other.gameObject.layer != LayerMask.NameToLayer(interactableLayer))
        {
            return;
        }
        Vector3 colisionPoint = other.ClosestPoint(transform.position);
        interactionButton.InteractWithObject(other.gameObject, colisionPoint);
    }
}
