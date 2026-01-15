using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System;

public enum ServerRequestType
{
    handShake,
    getProjectsList,
    loadProject
}

public class ServerConexion : MonoBehaviour
{
    public string OnlineURL = "http://vps-4ba6a91e.vps.ovh.net:8080";
    public string LocalTestURL = "http://192.168.10.228:8080";

    public bool isTestLocal = false;

    public ProjectSelection projectSelection;

    private String textResponse = "";
    private string projectName = "";

    public IEnumerator RequestFromServer(ServerRequestType requestType)
    {
        string requestTypeText = getRequestString(requestType);
        Debug.Log("Starting " + requestTypeText + " with server...");
        if (isTestLocal)
        {
            OnlineURL = LocalTestURL;
        }
        string url = $"{OnlineURL}" + requestTypeText;

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(requestTypeText + " failed: " + request.error);
                yield break;
            }

            textResponse = request.downloadHandler.text;
        }
    }

    public string getRequestString(ServerRequestType requestType)
    {
        switch (requestType)
        {
            case ServerRequestType.handShake:
                return "/handshake";
            case ServerRequestType.getProjectsList:
                return "/listProjects";
            case ServerRequestType.loadProject:
                return "/loadProject?proyectName=" + Uri.EscapeDataString(projectName);
            default:
                return "";
        }
    }

    public IEnumerator StartProjectSelection()
    {
        yield return StartCoroutine(
            RequestFromServer(ServerRequestType.getProjectsList)
        );
        projectSelection.serverConexion = this;
        Debug.Log("Respuesta final: " + textResponse);
        projectSelection.gameObject.SetActive(true);
        projectSelection.LoadProjectNames( textResponse );
    }

    public IEnumerator LoadProjectFromServer(string projectName)
    {
        this.projectName = projectName;
        yield return StartCoroutine(
            RequestFromServer(ServerRequestType.loadProject)
        );
        Debug.Log("Project loaded: " + textResponse);
    }
}