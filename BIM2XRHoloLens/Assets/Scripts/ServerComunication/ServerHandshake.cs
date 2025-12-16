using UnityEngine;
using UnityEngine.Networking;
using System.Collections;

public class ServerHandshake : MonoBehaviour
{
    public string serverUrl = "vps-4ba6a91e.vps.ovh.net";
    public IEnumerator Handshake()
    {
        string url = $"{serverUrl}/handshake";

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