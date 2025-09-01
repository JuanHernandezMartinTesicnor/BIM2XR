using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HandAdjust : MonoBehaviour
{
    public BoxCollider grabCol;

    private bool isAdjusting = false;
    private ButtonElements btnElements;

    public void Start()
    {
        btnElements = GetComponent<ButtonElements>();
    }

    public void HandAdjustButtonPressed()
    {
        isAdjusting = !isAdjusting;
        btnElements.togleIndicator.SetActive(isAdjusting);
        grabCol.enabled = isAdjusting;
    }
}



/*
public GameObject grabbingCube;
    public GameObject modelsGameobject;
    public Transform XrRig;

    private Vector3 startingPosCube;
    private Vector3 startingRotCube;
    private Vector3 startingPosModels;
    private Vector3 startingRotModels;
    private ButtonElements btnElements;
    private bool isAdjusting = false;

    public void Start()
    {
        btnElements = GetComponent<ButtonElements>();
    }

    public void HandAdjustButtonPressed()
    {
        isAdjusting = !isAdjusting;
        grabbingCube.SetActive(isAdjusting);
        btnElements.togleIndicator.SetActive(isAdjusting);
        startingPosCube = grabbingCube.transform.position;
        startingRotCube = grabbingCube.transform.eulerAngles;
        startingPosModels = modelsGameobject.transform.position;
        startingRotModels = modelsGameobject.transform.eulerAngles;
    }

    // Update is called once per frame
    void Update()
    {
        if (isAdjusting)
        {
            AdjustPosition();
            //AdjustRotation();
        }
    }

    private void AdjustPosition()
    {
        Vector3 newOffset = grabbingCube.transform.position - startingPosCube;
        newOffset.y = 0;

        Vector3 newModelPos = startingPosModels + newOffset;
        modelsGameobject.transform.position = newModelPos;
    }

    private void AdjustRotation()
    {
        Vector3 newRotOffset = grabbingCube.transform.eulerAngles - startingRotCube;
        newRotOffset.x = 0;
        newRotOffset.z = 0;
        Vector3 newModelRot = startingRotModels + newRotOffset;
        modelsGameobject.transform.eulerAngles = startingRotModels;
        modelsGameobject.transform.RotateAround(XrRig.position, Vector3.up, newModelRot.y);
    }
*/
