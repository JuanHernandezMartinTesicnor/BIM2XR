using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System;

public class ServerHandshake : MonoBehaviour
{
    public string OnlineURL = "http://vps-4ba6a91e.vps.ovh.net:8080";
    public string LocalTestURL = "http://192.168.10.228:8080";

    public bool isTestLocal = false;

    public String textResponse = "";
    
    public IEnumerator RequestFromServer( string requestType )
    {
        Debug.Log("Starting " + requestType + " with server...");
        if (isTestLocal)
        {
            OnlineURL = LocalTestURL;
        }
        string url = $"{OnlineURL}" + requestType;

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(requestType + " failed: " + request.error);
                yield break;
            }

            Debug.Log( requestType + " response: " + request.downloadHandler.text);
            textResponse = request.downloadHandler.text;
        }
    }
}