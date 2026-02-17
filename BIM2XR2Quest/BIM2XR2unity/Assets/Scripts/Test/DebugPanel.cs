using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Text;

public class DebugPanel : MonoBehaviour
{
    public TMP_Text debugText;
    private StringBuilder logBuilder = new StringBuilder();
    private int maxLines = 200;

    void OnEnable()
    {
        Application.logMessageReceived += HandleLog;
    }

    void OnDisable()
    {
        Application.logMessageReceived -= HandleLog;
    }

    void HandleLog(string logString, string stackTrace, LogType type)
    {
        // Color según tipo
        string color =
            type == LogType.Error || type == LogType.Exception ? "<color=red>" :
            type == LogType.Warning ? "<color=yellow>" :
            "<color=white>";

        logBuilder.AppendLine($"{color}{logString}</color>");

        // Limitar número de líneas
        var lines = logBuilder.ToString().Split('\n');
        if (lines.Length > maxLines)
        {
            logBuilder.Clear();
            for (int i = lines.Length - maxLines; i < lines.Length; i++)
                logBuilder.AppendLine(lines[i]);
        }

        debugText.text = logBuilder.ToString();
    }
}
