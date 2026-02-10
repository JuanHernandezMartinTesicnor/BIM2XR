using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

public class LogInText : MonoBehaviour
{
    public DataReceiver dataReceiver;
    public bool test = false;
    public String tewstUserName;
    public String testPassword;
    public String userName;
    public String password;
    public TextMeshPro userNameText;
    public TextMeshPro passwordText;
    public ServerConexion serverConexion;

    public void Start()
    {
        if (test)
        {
            userName = tewstUserName;
            password = testPassword;
            userNameText.text = userName;
            passwordText.text = password;
        }
    }

    public void LoginFromButton()
    {
        StartCoroutine(LogIn());
    }

    public IEnumerator LogIn()
    {
        userName = userNameText.text;
        password = passwordText.text;
        serverConexion.username = userName;
        serverConexion.password = password;
        yield return serverConexion.RequestFromServer(ServerRequestType.login);
        string response = serverConexion.textResponse;
        if (response.Contains("Login successful"))
        {
            Debug.Log("Login successful");
            dataReceiver.StartListeningOnline();
            this.gameObject.SetActive(false);
        }
        else
        {
            userNameText.text = "Login failed";
            passwordText.text = "";
        }

    }
}
