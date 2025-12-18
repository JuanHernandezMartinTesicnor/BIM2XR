using UnityEngine;
using UnityEngine.Networking;
using System.Collections;

public class ServerHandshake : MonoBehaviour
{
    public string OnlineURL = "http://vps-4ba6a91e.vps.ovh.net:8080";
    public string LocalTestURL = "http://192.168.10.228:8080";

    public bool isTestLocal = false;
    
    public IEnumerator Handshake()
    {
        Debug.Log("Starting handshake with server...");
        if (isTestLocal)
        {
            OnlineURL = LocalTestURL;
        }
        string url = $"{OnlineURL}/handshake";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Handshake failed: " + request.error);
                yield break;
            }

            Debug.Log("Handshake response: " + request.downloadHandler.text);
        }
    }
}