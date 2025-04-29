using System.Collections;
using System.Collections.Generic;
using Microsoft.MixedReality.Toolkit.UI;
using TMPro;
using UnityEngine;

public class ChangeRoomButtons : MonoBehaviour
{
    public List<GameObject> roomCenters = new List<GameObject>();
    public Transform cameraTransform;
    public ButtonConfigHelper buttonConfigHelper;
    public Maquete maquete;
    public float userHeight = 1.6f;

    private int currentRoomIndex = 0;
    [HideInInspector]
    public DataReceiver dataReceiver;
    [HideInInspector]
    public ButtonsManager buttonsManager;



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
        dataReceiver.showFavModel();
        buttonsManager.roomChoosed = true;
        if (roomCenters.Count == 0)
        {
            return;
        }

        Vector3 nextPosition = roomCenters[currentRoomIndex].transform.position;
        nextPosition.y += userHeight;
        cameraTransform.position = nextPosition;
        maquete.ChooseRoomCenter(currentRoomIndex);
        UpdateRoomName();
    }

    public void UpdateRoomName()
    {
        buttonConfigHelper.MainLabelText = "Sala\n" + (currentRoomIndex + 1) + " de " + roomCenters.Count;
    }

    public void DelayedGoToRoom()
    {
        Invoke(nameof(GoToRoom), buttonsManager.animTime * 1.5f);
    }

    public void CreateMaquete()
    {
        maquete.CreateMaquete(dataReceiver.GetFavModel(), roomCenters);
    }
}
