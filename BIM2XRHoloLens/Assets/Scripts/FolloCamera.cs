using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FollowCamera : MonoBehaviour
{
    public Transform target; // El objeto al que la cámara seguirá

    public void Update()
    {
        UpdatePosition();
        UpdateRotation();
    }


    public void UpdatePosition()
    {
        Vector3 nextPostion = new Vector3();
        nextPostion.x = target.position.x;
        nextPostion.z = target.position.z;

        transform.position = nextPostion;
    }

    public void UpdateRotation()
    {
        Vector3 nextRotation = new Vector3();
        nextRotation.y = target.rotation.eulerAngles.y;
        transform.rotation = Quaternion.Euler(nextRotation);
    }
}
