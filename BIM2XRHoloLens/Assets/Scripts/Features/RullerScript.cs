using System.Collections;
using System.Collections.Generic;
using Microsoft.MixedReality.Toolkit.UI;
using UnityEngine;

public class RullerScript : MonoBehaviour
{
    public Transform leftEnd;
    public Transform rightEnd;
    public Transform leftHandle;
    public Transform rightHandle;
    public float textOffsetY = 0.1f;
    public GameObject rullerTextGameObject;
    public LineRenderer lineRenderer;

    private ButtonConfigHelper rullerText;
    private Vector3 leftHandleStartPosition;
    private Vector3 rightHandleStartPosition;

    

    public void Awake()
    {
        leftHandleStartPosition = leftHandle.position;
        rightHandleStartPosition = rightHandle.position;
        rullerText = rullerTextGameObject.GetComponent<ButtonConfigHelper>();
    }

    void Update()
    {
        lineRenderer.SetPosition(0, leftEnd.position);
        lineRenderer.SetPosition(1, rightEnd.position);

        // move the text in the midle of the handles
        Vector3 midPoint = (leftHandle.position + rightHandle.position) / 2;
        rullerText.transform.position = new Vector3(midPoint.x, midPoint.y + textOffsetY, midPoint.z);
        rullerText.transform.LookAt(Camera.main.transform.position);
        //the text is inverted, so we need to rotate it
        rullerText.transform.Rotate(0, 180, 0);

        // update the text with the distance between the handles
        float distance = Vector3.Distance(leftHandle.position, rightHandle.position);
        rullerText.MainLabelText = distance.ToString("F2") + " m";

        // make the handles face each others
        leftHandle.LookAt(rightHandle);
        rightHandle.LookAt(leftHandle);
    }

    public void ResetHandles()
    {
        leftHandle.position = leftHandleStartPosition;
        rightHandle.position = rightHandleStartPosition;
    }
}
