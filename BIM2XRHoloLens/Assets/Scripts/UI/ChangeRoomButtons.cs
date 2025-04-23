using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChangeRoomButtons : MonoBehaviour
{
    public List<GameObject> roomCenters = new List<GameObject>();
    public Transform cameraTransform;
    public int currentRoomIndex = 0;
    public DataReceiver dataReceiver;


    public void GoToNextRoom()
    {
        currentRoomIndex++;
        if( currentRoomIndex >= roomCenters.Count )
        {
            currentRoomIndex = 0;
        }
        GoToRoom();
    }

    public void GoToPrevRoom()
    {
        currentRoomIndex++;
        if( currentRoomIndex >= roomCenters.Count )
        {
            currentRoomIndex = 0;
        }
        GoToRoom();
    }

    public void GoToRoom()
    {
        if( roomCenters.Count == 0 )
        {
            return;
        }

        cameraTransform.position = roomCenters[currentRoomIndex].transform.position;
    }

}
