using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System;

public enum ServerRequestType
{
    handShake,
    getProjectsList,
    loadProject,
    getQRData,
    getGLBList,
    getGLBFile,
    getPointFileList,
    getPointFile,
    getRoomCenters,
    login,
    getNotes,
    setNotes
}

public class ServerConexion : MonoBehaviour
{
    public string OnlineURL = "http://vps-4ba6a91e.vps.ovh.net:8080";
    public string LocalTestURL = "http://localhost:8080";

    public bool isTestLocal = false;

    public ProjectSelection projectSelection;

    public string testUserName = "abaigar";
    public string testPassword = "7684";

    [HideInInspector]
    public DataReceiver dataReceiver;

    [HideInInspector]
    public String textResponse = "";
    [HideInInspector]
    public string projectName = "";
    [HideInInspector]
    public string glbFileName = "";
    [HideInInspector]
    public byte[] binaryResponse;
    [HideInInspector]
    public string username = "";
    [HideInInspector]
    public string password = "";
    [HideInInspector]
    bool isLoggedIn = false;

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

            if (requestType == ServerRequestType.getGLBFile || requestType == ServerRequestType.getPointFile)
            {
                binaryResponse = request.downloadHandler.data;
            }
            else
            {
                textResponse = request.downloadHandler.text;
            }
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
                return "/loadProject?projectName=" + Uri.EscapeDataString(projectName);
            case ServerRequestType.getQRData:
                return "/getQRData?projectName=" + Uri.EscapeDataString(projectName);
            case ServerRequestType.getGLBList:
                return "/getGLBList?projectName=" + Uri.EscapeDataString(projectName);
            case ServerRequestType.getGLBFile:
                return "/getGLBFile?projectName=" + Uri.EscapeDataString(projectName) + "&fileName=" + Uri.EscapeDataString(glbFileName);
            case ServerRequestType.getPointFileList:
                return "/getPointFileList?projectName=" + Uri.EscapeDataString(projectName);
            case ServerRequestType.getPointFile:
                return "/getPointFile?projectName=" + Uri.EscapeDataString(projectName) + "&fileName=" + Uri.EscapeDataString(glbFileName);
            case ServerRequestType.getRoomCenters:
                return "/getRoomCenters?projectName=" + Uri.EscapeDataString(projectName);
            case ServerRequestType.login:
                return "/login?username=" + Uri.EscapeDataString(username) + "&password=" + Uri.EscapeDataString(password);
            case ServerRequestType.getNotes:
                return "/getNotes?projectName=" + Uri.EscapeDataString(projectName);
            case ServerRequestType.setNotes:
                return "/setNotes?projectName=" + Uri.EscapeDataString(projectName) + "&notesData=" + Uri.EscapeDataString(textResponse);
            default:
                return "";
        }
    }

    public IEnumerator StartProjectSelection()
    {
        //username = testUserName;
        //password = testPassword;
        //yield return StartCoroutine(RequestFromServer(ServerRequestType.login));
        //Debug.Log("Login response: " + textResponse);
        //isLoggedIn = textResponse == "success";
        yield return StartCoroutine(
            RequestFromServer(ServerRequestType.getProjectsList)
        );
        projectSelection.serverConexion = this;
        Debug.Log("Respuesta final: " + textResponse);
        projectSelection.gameObject.SetActive(true);
        projectSelection.LoadProjectNames(textResponse);
    }

    public void StartProjectLoad(string projectName)
    {
        this.projectName = projectName;
        StartCoroutine(dataReceiver.ReceiveDataOnline());
    }
}