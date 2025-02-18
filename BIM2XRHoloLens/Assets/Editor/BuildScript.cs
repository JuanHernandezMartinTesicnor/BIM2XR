using UnityEditor;
using UnityEngine;

public class BuildScript
{
    [MenuItem("Build/Build UWP")]
    public static void BuildUWP()
    {
        string[] scenes = { "Assets/Scenes/QR.unity", "Assets/Scenes/HologramOffice.unity" };
        string buildPath = "Builds/UWP";
        BuildPipeline.BuildPlayer(scenes, buildPath, BuildTarget.WSAPlayer, BuildOptions.None);
        Debug.Log("Build completed!");
    }
}

