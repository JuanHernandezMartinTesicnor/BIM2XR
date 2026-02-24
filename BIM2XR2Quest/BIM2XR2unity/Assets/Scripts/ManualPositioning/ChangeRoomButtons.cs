using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ChangeRoomButtons : MonoBehaviour
{
    public List<GameObject> roomCenters = new List<GameObject>();
    public Transform cameraTransform;
    public Transform modelsParent;
    public TextMeshPro RoomText;
    public Maquete maquete;
    public float userHeight = 1.6f;

    [HideInInspector]
    public int currentRoomIndex = 0;
    [HideInInspector]
    public DataReceiver dataReceiver;
    [HideInInspector]
    public ButtonsManager buttonsManager;
    

    public void DeleteMaquete()
    {
        maquete.DeleteMaquete();
    }



    public void GoToNextRoom()
    {
        currentRoomIndex++;
        if (currentRoomIndex >= roomCenters.Count)
        {
            currentRoomIndex = 0;
        }
        GoToRoom();
    }

    public void GoToPrevRoom()
    {
        currentRoomIndex--;
        if (currentRoomIndex < 0)
        {
            currentRoomIndex = roomCenters.Count - 1;
        }
        GoToRoom();
    }

    public void GoToRoom()
    {
        buttonsManager.roomChoosed = true;
        buttonsManager.parentButtonsManager.roomChoosed = true;
        if (roomCenters.Count == 0)
        {
            return;
        }

        modelsParent.position = Vector3.zero;   // Reset parent before getting the next position. 
        modelsParent.rotation = Quaternion.identity;   // Reset parent rotation before getting the next position.
        Vector3 nextPosition = roomCenters[currentRoomIndex].transform.position;
        //nextPosition.y += userHeight;
        //cameraTransform.position = nextPosition;
        modelsParent.position = cameraTransform.position - nextPosition;   // Move the models to our position (camera position)
        modelsParent.position -= new Vector3(0.0f, userHeight, 0.0f);
        modelsParent.RotateAround(cameraTransform.position, Vector3.up, cameraTransform.eulerAngles.y);
        maquete.ChooseRoomCenter(currentRoomIndex);
        dataReceiver.currentRoom = currentRoomIndex;
        UpdateRoomName();
    }

    public void UpdateRoomName()
    {
        RoomText.text = "Sala\n" + (currentRoomIndex + 1) + " de " + roomCenters.Count;
    }

    public void DelayedGoToRoom()
    {
        Invoke(nameof(GoToRoom), buttonsManager.animTime * 1.5f);
    }

    public void CreateMaquete()
    {
        maquete.CreateMaquete(dataReceiver.gameObject, roomCenters);
    }
}
