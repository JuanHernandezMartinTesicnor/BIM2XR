using System.Collections;
using System.Collections.Generic;
using Microsoft.MixedReality.Toolkit.Input;
using Microsoft.MixedReality.Toolkit.Utilities;
using UnityEngine;

public class SphereInterator : MonoBehaviour
{
    public bool isLeftHand = true;
    public InteractionButton interactionButton;
    public float zOffset = 0.1f;
    public bool isInteractionActive = false;

    void Update()
    {
        if (isLeftHand)
        {
            if (HandJointUtils.TryGetJointPose(TrackedHandJoint.IndexTip, Handedness.Left, out MixedRealityPose pose))
            {
                transform.position = pose.Position + pose.Forward * zOffset;
                transform.rotation = pose.Rotation;
            }
        }
        else
        {
            if (HandJointUtils.TryGetJointPose(TrackedHandJoint.IndexTip, Handedness.Right, out MixedRealityPose pose))
            {
                transform.position = pose.Position + pose.Forward * zOffset;
                transform.rotation = pose.Rotation;
            }
        }
    }

    public void OnTriggerEnter(Collider other)
    {
        if (!isInteractionActive)
        {
            return;
        }
        if (other.gameObject == interactionButton.dataReceiver.gameObject)
        {
            return;
        }
        Vector3 colisionPoint = other.ClosestPoint(transform.position);
        interactionButton.InteractWithObject(other.gameObject, colisionPoint);
    }
}
