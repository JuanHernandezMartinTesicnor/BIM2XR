using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class ExportResults : ScriptableObject
{
    public void ExportRegistrationResult(ref RegistrationManager regManager)
    {
        int selectedCandidate = regManager.GetSelectedCandidate();
        if (selectedCandidate == -1)
        {
            Debug.Log("ERROR: ¡No hay ningún resultado que exportar!");
            return;
        }

        string date = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
        string targetPath = Application.persistentDataPath + "/target-" + date + ".ply";
        string candidatePath = Application.persistentDataPath + "/candidate-" + date + ".ply";

        StreamWriter writer = new StreamWriter(targetPath);

        Vector3[] targetPCD = regManager.GetTargetPCD();

        WritePLYHeader(ref writer, targetPCD.Length);

        for (int i = 0; i < regManager.GetTargetPCD().Length; i++)
        {
            writer.WriteLine(targetPCD[i].x + " " + targetPCD[i].y + " " + targetPCD[i].z);
        }

        writer.Close();

        writer = new StreamWriter(candidatePath);

        Vector3[] candidatePCD = regManager.GetCandidatePCD(selectedCandidate);

        WritePLYHeader(ref writer, candidatePCD.Length);

        Matrix4x4 transformMatrix = regManager.GetTransformMatrix();

        for (int i = 0; i < candidatePCD.Length; i++)
        {
            Vector3 point = transformMatrix.MultiplyPoint(candidatePCD[i]);
            writer.WriteLine(point.x + " " + point.y + " " + point.z);
        }

        writer.Close();

        Debug.Log("Results exported successfully");
    }

    void WritePLYHeader(ref StreamWriter writer, int pointsCount)
    {
        // Magic number
        writer.WriteLine("ply");
        // Format
        writer.WriteLine("format ascii 1.0");
        // Comment
        writer.WriteLine("comment Created in BIM2XR Unity App");
        // Add element
        writer.WriteLine("element vertex " + pointsCount);
        // Add properties
        writer.WriteLine("property float x");
        writer.WriteLine("property float y");
        writer.WriteLine("property float z");
        // End header
        writer.WriteLine("end_header");
    }
}
