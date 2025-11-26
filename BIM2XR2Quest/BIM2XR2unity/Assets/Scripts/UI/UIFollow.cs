using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public class UIFollow : MonoBehaviour
{
    public Transform XrCameraTrasnform;
    public Transform handMenuTransform;
    public float stiffness = 0.2f;



    // Update is called once per frame
    void LateUpdate()
    {
        transform.DOMove(handMenuTransform.position, stiffness);
        transform.LookAt(XrCameraTrasnform);
        transform.Rotate(0, 180, 0);

        //detect the palm pose of the hand menu to activate or deactivate the menu
    }
}
