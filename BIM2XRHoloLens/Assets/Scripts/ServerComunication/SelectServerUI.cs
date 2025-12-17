using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SelectServerUI : MonoBehaviour
{
    public DataReceiver dataReceiver;

    public void StartLocalServer()
    {
        dataReceiver.StartListeningMDNS();
        this.gameObject.SetActive(false);
    }

    public void StartOnlineServer()
    {
        dataReceiver.StartListeningOnline();
        this.gameObject.SetActive(false);
    }
}
