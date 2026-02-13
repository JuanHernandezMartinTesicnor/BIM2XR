using System;
using Microsoft.MixedReality.Toolkit.Experimental.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class LogInText : MonoBehaviour
{
    public DataReceiver dataReceiver;
    public bool isTest = false;
    public String tewstUserName;
    public String testPassword;
    public String userName;
    public String password;
    public TextMeshPro userNameText;
    public TextMeshPro passwordText;
    public ServerConexion serverConexion;

    private MixedRealityKeyboard mixedRealityKeyboard;
    private bool isUserNameSelected = false;
    private bool isPasswordSelected = false;
    private bool firstUserWriting = true;
    private bool firstPasswordWriting = true;


    public void Start()
    {
        mixedRealityKeyboard = GetComponent<MixedRealityKeyboard>();
        if (isTest)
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

    public void WriteUser()
    {
        isUserNameSelected = true;
        isPasswordSelected = false;
        if (firstUserWriting && !isTest)
        {
            userNameText.text = "";
            firstUserWriting = false;
        }
        mixedRealityKeyboard.ShowKeyboard(userNameText.text);
    }

    public void WritePassword()
    {
        isUserNameSelected = false;
        isPasswordSelected = true;
        if (firstPasswordWriting && !isTest)
        {
            passwordText.text = "";
            firstPasswordWriting = false;
        }
        mixedRealityKeyboard.ShowKeyboard(passwordText.text);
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

    void Update()
    {
        string keyboardText = mixedRealityKeyboard.Text;
        if (isUserNameSelected)
        {
            userNameText.text = keyboardText;
        }
        else if (isPasswordSelected)
        {
            passwordText.text = keyboardText;
        }
    }
}
