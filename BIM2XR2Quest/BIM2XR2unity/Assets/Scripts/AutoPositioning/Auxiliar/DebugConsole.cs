using System;
using System.Collections;
using System.Collections.Generic;
//using System.Runtime.Remoting.Contexts;
using TMPro;
using UnityEngine;

public class DebugConsole : MonoBehaviour
{
    [SerializeField]
    private TMP_Text consoleText;
    private string logOutput = "";

    private void Awake()
    {
        Application.logMessageReceived += HandleLog;
    }

    private void OnDestroy()
    {
        Application.logMessageReceived -= HandleLog;
    }

    private void OnEnable()
    {
        consoleText.text = logOutput;
    }

    void HandleLog(string logString, string stackTrace, LogType type)
    {
        logOutput = DateTime.UtcNow.ToString("H:mm:ss > ") + logString + "\n" + logOutput;

        if (this.enabled)
        {
            consoleText.text = logOutput;
        }
    }
}
