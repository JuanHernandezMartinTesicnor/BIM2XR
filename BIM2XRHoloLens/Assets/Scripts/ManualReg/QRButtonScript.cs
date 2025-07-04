using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class QRButtonScript : MonoBehaviour
{
    public QRManager qrManager;

    public void QRButtonClick()
    {
        qrManager.ScanQR();
    }
}
