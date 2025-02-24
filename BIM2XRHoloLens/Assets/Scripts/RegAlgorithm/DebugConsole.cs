using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class DebugConsole : MonoBehaviour
{
    [SerializeField]
    private TMP_Text consoleText;

    public void Println(string text)
    {
        consoleText.text = DateTime.UtcNow.ToString("H:mm:ss > ") + text + "\n" + consoleText.text;
    }

    public void Clear()
    {
        consoleText.text = "";
    }
}
