using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class PrefabInstanciator : MonoBehaviour
{
    public GameObject prefab;
    public TextMeshPro buttonText;
    public Transform instancePos;

    public void Start()
    {
        if (buttonText != null && prefab != null)
        {
            buttonText.text = prefab.name;
        }
    }

    public void OnButtonPress()
    {
        Instantiate(prefab, instancePos.position, Quaternion.identity);
    }
}
