using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChangeRoomButtons : MonoBehaviour
{
    public List<GameObject> roomCenters = new List<GameObject>();
    public Transform cameraTransform;

    private int currentRoomIndex = 0;
    [HideInInspector]
    public DataReceiver dataReceiver;
    [HideInInspector]
    public ButtonsManager buttonsManager;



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
        currentRoomIndex--;
        if( currentRoomIndex < 0 )
        {
            currentRoomIndex = roomCenters.Count - 1;
        }
        GoToRoom();
    }

    public void GoToRoom()
    {
        dataReceiver.showFavModel();
        buttonsManager.roomChoosed = true;
        if( roomCenters.Count == 0 )
        {
            return;
        }

        cameraTransform.position = roomCenters[currentRoomIndex].transform.position;
    }

}
