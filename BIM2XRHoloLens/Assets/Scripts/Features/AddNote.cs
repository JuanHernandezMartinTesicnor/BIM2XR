using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AddNote : MonoBehaviour
{
    public GameObject objectNotePrefab;

    public void ShowKeyboard()
    {
        Vector3 pos = transform.position;
        pos.y -= 0.027f;
        Instantiate(objectNotePrefab, pos, transform.rotation);
    }
}
