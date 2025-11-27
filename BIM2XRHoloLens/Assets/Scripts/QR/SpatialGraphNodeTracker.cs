using UnityEngine;
using System;
using Microsoft.MixedReality.OpenXR;

public class SpatialGraphNodeTracker : MonoBehaviour
{
    private Guid _id;
    public Guid Id
    {
        get { return _id; }
        set
        {
            _id = value;
            InitializeNode();
        }
    }

    private SpatialGraphNode node;

    private void InitializeNode()
    {
        if (_id == Guid.Empty) return;
        node = SpatialGraphNode.FromStaticNodeId(_id);
    }

    void Update()
    {
        if (_id == Guid.Empty) return;

        Pose pose = Pose.identity;

        if (node != null && node.TryLocate(FrameTime.OnBeforeRender, out pose))
        {
            if (Camera.main.transform.parent != null)
            {
                pose = pose.GetTransformedBy(Camera.main.transform.parent);
            }
            transform.SetPositionAndRotation(pose.position, pose.rotation);
            Debug.Log("Located position (" + pose.position + ") rotation (" + pose.rotation + ")");
        }
        else
        {
            Debug.Log("Cannot locate QR: " + _id);
        }
    }
}