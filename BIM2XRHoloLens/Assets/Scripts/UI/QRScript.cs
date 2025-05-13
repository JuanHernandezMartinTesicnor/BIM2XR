using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class QRScript : MonoBehaviour
{
    public DataReceiver dataReceiver;

    public void QRButtonClick()
    {
        print(dataReceiver.qrDataReceiver.QRPosition);
        print(dataReceiver.qrDataReceiver.QRRotation);
    }
}
