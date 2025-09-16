using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PrefabInstanciator : MonoBehaviour
{
    public GameObject prefab;
    public Transform instancePos;

    public void OnButtonPress()
    {
        Instantiate(prefab, instancePos.position, Quaternion.identity);
    }
}
