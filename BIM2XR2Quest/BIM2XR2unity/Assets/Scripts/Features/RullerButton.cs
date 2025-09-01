using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

public class RullerButton : MonoBehaviour
{
    public Transform rullerPosition;
    public GameObject rullerGameObject;

    public void ToggleRuller()
    {
        rullerGameObject.SetActive(!rullerGameObject.activeSelf);
        if (rullerGameObject.activeSelf)
        {
            rullerGameObject.transform.position = Vector3.up;
            rullerGameObject.transform.eulerAngles = Vector3.zero;
            rullerGameObject.GetComponent<RullerScript>().ResetHandles();
            rullerGameObject.transform.position = rullerPosition.position;
            rullerGameObject.transform.rotation = rullerPosition.rotation;
        }
    }
}
