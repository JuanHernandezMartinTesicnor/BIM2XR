using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class SimilarRegResults : MonoBehaviour
{
    public DataReceiver model;
    public GameObject nextSimilarResultsButton;
    public GameObject prevSimilarResultsButton;

    [HideInInspector]
    public List<Matrix4x4> regTransforms = new List<Matrix4x4>();
    public List<int> regResultsRoomIndexes = new List<int>();
    private int currentRoomIndex = 0;

    public void goToNextSimilarResult()
    {
        model.currentRoom = regResultsRoomIndexes[0];

        currentRoomIndex++;
        if (currentRoomIndex >= regTransforms.Count)
        {
            currentRoomIndex = 0;
        }
    }
}
