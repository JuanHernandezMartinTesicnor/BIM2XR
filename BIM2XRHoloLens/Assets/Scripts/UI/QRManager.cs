using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class QRManager : MonoBehaviour
{
    public DataReceiver model;
    public GameObject holoCamera;
    public GameObject UI;
    public GameObject qrCamera;
    public GameObject qrImage;
    public float timeToScanQR;

    public void ScanQR()
    {
        holoCamera.SetActive(false);
        UI.SetActive(false);
        qrCamera.SetActive(true);
        qrImage.SetActive(true);

        Invoke(nameof(EndQRScan), timeToScanQR);
    }


    private void EndQRScan()
    {
        qrCamera.SetActive(false);
        qrImage.SetActive(false);
        holoCamera.SetActive(true);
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
        model.ShowAllModels();
        EndQRScan();
    }
}
