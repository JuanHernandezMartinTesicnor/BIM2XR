using System.Collections;
using System.Collections.Generic;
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
            rullerGameObject.transform.position = rullerPosition.position;
            rullerGameObject.transform.rotation = rullerPosition.rotation;
        }
    }
}
