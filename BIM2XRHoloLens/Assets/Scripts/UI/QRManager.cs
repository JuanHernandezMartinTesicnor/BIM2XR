using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class QRManager : MonoBehaviour
{
    public ManualRoomSelector manualRoomSelector;
    public DataReceiver dataReceiver;
    public ButtonsManager buttonsManager;
    public DataReceiver model;
    public GameObject holoCamera;
    public GameObject UI;
    public GameObject qrCamera;
    public GameObject qrImage;
    public float timeToScanQR;

    private List<GameObject> activeModels = new List<GameObject>();

    public void ScanQR()
    {

        UI.SetActive(false);
        activeModels = model.HideModels();
        //holoCamera.SetActive(false);
        qrCamera.SetActive(true);
        qrImage.SetActive(true);

        Invoke(nameof(EndQRScan), timeToScanQR);
    }


    private void EndQRScan()
    {
        qrCamera.SetActive(false);
        qrImage.SetActive(false);
        //holoCamera.SetActive(true);
        UI.SetActive(true);
        CancelInvoke(nameof(EndQRScan));
    }

    public void QRFound()
    {
        model.transform.position = Vector3.zero;   // Reset parent before getting the next position. 
        Vector3 nextPosition = model.qrDataReceiver.QRPosition;
        model.transform.position = holoCamera.transform.position - nextPosition;   // Move the models to our position (camera position)
        model.transform.eulerAngles = model.qrDataReceiver.QRRotation;
        model.transform.position -= new Vector3(0.0f, 1.6f, 0.0f);
        buttonsManager.roomChoosed = true;
        buttonsManager.parentButtonsManager.roomChoosed = true;
        buttonsManager.ResetButtons();
        int QRRoom = getQRCurrRoom();
        dataReceiver.currentRoom = QRRoom;


        if (activeModels.Count == 0)
        {
            model.ShowAllModels();
        }
        else
        {
            model.ShowModels(activeModels);
        }
        EndQRScan();
    }


    private int getQRCurrRoom()
    {
        int closestRoomIndex = -1;
        float minDistance = float.MaxValue;
        for (int roomCntrIndx = 0; roomCntrIndx < manualRoomSelector.roomCenters.Count; roomCntrIndx++)
        {
            float distance = Vector3.Distance(manualRoomSelector.roomCenters[roomCntrIndx].transform.position, model.transform.position);
            if (distance < minDistance)
            {
                minDistance = distance;
                closestRoomIndex = roomCntrIndx;
            }
        }

        print("Closest room index: " + closestRoomIndex);
        return closestRoomIndex;
    }
}
