using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SphereInterator : MonoBehaviour
{
    public InteractionButton interactionButton;
    public Transform indexPos;
    public string interactableLayer;

    private Rigidbody rb;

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
        if( other.gameObject.layer != LayerMask.NameToLayer(interactableLayer))
        {
            return;
        }
        
        print("SphereInteractor OnTriggerEnter with: " + other.gameObject.name);
        interactionButton.InteractWithObject(other.gameObject);
    }
}
