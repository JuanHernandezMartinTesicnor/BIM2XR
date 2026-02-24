using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class ManualRoomSelector : MonoBehaviour
{
    public ButtonsManager buttonsManager;
    public DataReceiver dataReceiver;
    public Transform centerParent;
    public GameObject roomCenterPrefab;
    public List<GameObject> roomCenters = new List<GameObject>();
    public ChangeRoomButtons changeRoomButtons;
    public GameObject roomSelectorButtons;


    private bool isFirstTime = true;
    private bool isRoomCentersCreated = false;

    public void DeleteMaquete()
    {
        changeRoomButtons.DeleteMaquete();
    }

    public void DeleteRoomCenters()
    {
        isRoomCentersCreated = false;
        isFirstTime = true;
        foreach (GameObject roomCenter in roomCenters)
        {
            Destroy(roomCenter);
        }
        roomCenters.Clear();
    }

    public void InitMaquete()
    {
        changeRoomButtons.CreateMaquete();
    }

    public void ToggleRoomSelectorButtons()
    {
        if (isFirstTime)
        {
            
            isFirstTime = false;

            if (!dataReceiver.IsAnyModelActive())
            {
                dataReceiver.ShowAllModels();
            }
        }

        roomSelectorButtons.SetActive(!roomSelectorButtons.activeSelf);
        buttonsManager.ToggleHighlightButton(gameObject);

        if (roomSelectorButtons.activeSelf)
        {
            if (dataReceiver.currentRoom == -1)
            {
                dataReceiver.transform.eulerAngles = new Vector3(0, 0, 0);
                changeRoomButtons.DelayedGoToRoom();
            }
            else
            {
                changeRoomButtons.maquete.ChooseRoomCenter(dataReceiver.currentRoom);
                changeRoomButtons.UpdateRoomName();
            }
        }
    }

    public void CreateRoomCenters()
    {
        if (isRoomCentersCreated)
        {
            return;
        }

        isRoomCentersCreated = true;

        if (dataReceiver.roomCenterReceiver.thereAreRoomCenters)
        {
            Debug.Log("There are room centers received from the server. Creating them.");
            for (int i = 0; i < dataReceiver.roomCenterReceiver.roomCenters.Count; i++)
            {
                Vector3 currRoomCenter = dataReceiver.roomCenterReceiver.roomCenters[i];
                GameObject newRoomCenter = Instantiate(roomCenterPrefab, currRoomCenter, Quaternion.identity);
                newRoomCenter.name = "RoomCenter_" + i;
                //newRoomCenter.transform.SetParent(transform);
                roomCenters.Add(newRoomCenter);
                newRoomCenter.transform.SetParent(centerParent);
            }
        }
        else
        {
            for (int i = 0; i < dataReceiver.pointCloud.rooms.Count; i++)
        {
            if (!IsRoomValid(dataReceiver.pointCloud.rooms[i]))
            {
                Debug.LogWarning("Room " + i + " is not valid. Skipping.");
                continue;
            }

            Vector3 currRoomCenter = GetRoomCenter(dataReceiver.pointCloud.rooms[i]);
            GameObject newRoomCenter = Instantiate(roomCenterPrefab, currRoomCenter, Quaternion.identity);
            newRoomCenter.name = "RoomCenter_" + i;
            //newRoomCenter.transform.SetParent(transform);
            roomCenters.Add(newRoomCenter);
            newRoomCenter.transform.SetParent(centerParent);
        }
        }
        
        changeRoomButtons.roomCenters = roomCenters;
        changeRoomButtons.buttonsManager = buttonsManager;
        changeRoomButtons.dataReceiver = dataReceiver;
    }

    public bool IsRoomValid(Room room)
    {
        Vector3 center = Vector3.zero;
        for (int i = 0; i < room.numPoints; i++)
        {
            center.x += (float)room.points[i][0];
            center.y += (float)room.points[i][1];
            center.z -= (float)room.points[i][2];
        }
        center /= room.numPoints;

        // trow a raycast donwards to find the floor
        LayerMask floorLayer = LayerMask.GetMask("Floor");
        RaycastHit hit;
        if (Physics.Raycast(center, Vector3.down, out hit, floorLayer))
        {
            return true;
        }

        return false;
    }

    public Vector3 GetRoomCenter(Room room)
    {
        Vector3 center = Vector3.zero;
        for (int i = 0; i < room.numPoints; i++)
        {
            center.x += (float)room.points[i][0];
            center.y += (float)room.points[i][1];
            center.z -= (float)room.points[i][2];
        }
        center /= room.numPoints;

        // trow a raycast donwards to find the floor
        LayerMask floorLayer = LayerMask.GetMask("Floor");
        RaycastHit hit;
        if (Physics.Raycast(center, Vector3.down, out hit, floorLayer))
        {
            center.y = hit.point.y;
        }
        else
        {
            Debug.LogWarning("No floor found for room center.");
        }
        return center;
    }




}
