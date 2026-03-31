using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NoteSpawner : MonoBehaviour
{
    public GameObject notePrefab;

    public void SpawnNote()
    {
        Vector3 noteSpawnPoint = transform.position + transform.forward * 0.1f;
        Instantiate(notePrefab, noteSpawnPoint, transform.rotation);
    }
}
