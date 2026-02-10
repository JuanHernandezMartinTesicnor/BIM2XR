using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SelectServerUI : MonoBehaviour
{
    public DataReceiver dataReceiver;
    public GameObject loginUI;

    public void StartLocalServer()
    {
        dataReceiver.StartListeningMDNS();
        this.gameObject.SetActive(false);
    }

    public void StartOnlineServer()
    {
        loginUI.SetActive(true);
        this.gameObject.SetActive(false);
    }
}
