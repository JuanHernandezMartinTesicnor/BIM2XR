using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class ExportResults
{

    public void ExportRegistrationResult(ref RegistrationManager manager)
    {
        int selectedCandidate = manager.GetSelectedCandidate();
        if (selectedCandidate == -1)
        {
            Debug.Log("ERROR: ¡No hay ningún resultado que exportar!");
            return;
        }

        string date = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
        string targetPath = Application.persistentDataPath + "/target-" + date + ".ply";
        string candidatePath = Application.persistentDataPath + "/candidate-" + date + ".ply";
        string performancePath = Application.persistentDataPath + "/performance-" + date + ".csv";

        StreamWriter writer = new StreamWriter(targetPath);

        Vector3[] targetPCD = manager.GetTargetPCD();

        WritePLYHeader(ref writer, targetPCD.Length);

        for (int i = 0; i < manager.GetTargetPCD().Length; i++)
        {
            writer.WriteLine(targetPCD[i].x + " " + targetPCD[i].y + " " + targetPCD[i].z);
        }

        writer.Close();

        writer = new StreamWriter(candidatePath);

        Vector3[] candidatePCD = manager.GetCandidatePCD(selectedCandidate);

        WritePLYHeader(ref writer, candidatePCD.Length);

        Matrix4x4 transformMatrix = manager.GetTransformMatrix();

        for (int i = 0; i < candidatePCD.Length; i++)
        {
            Vector3 point = transformMatrix.MultiplyPoint(candidatePCD[i]);
            writer.WriteLine(point.x + " " + point.y + " " + point.z);
        }

        writer.Close();

        ExportPerformanceMetrics(ref manager, performancePath);

        Debug.Log("Results exported successfully");
    }

    private void ExportPerformanceMetrics(ref RegistrationManager manager, string filePath)
    {
        StreamWriter writer = new StreamWriter(filePath);

        UInt32[] RANSACTimes = manager.GetRANSACExecTimes();
        UInt32 ICPTime = manager.GetICPExecTime();
        float[] fitness = manager.GetFitnessResults();
        string zero = (0.0f).ToString();

        writer.WriteLine($"Room number;RANSAC Time;ICP Time;Fitness");

        for (int i = 0; i < manager.GetCandidateCount(); i++)
        {
            if (i == manager.GetSelectedCandidate())
            {
                writer.WriteLine($"{i};{RANSACTimes[i]};{ICPTime};{fitness[i]}");
            }
            else
            {
                writer.WriteLine($"{i};{RANSACTimes[i]};{zero};{fitness[i]}");
            }
        }

        writer.Close();
    }

    private void WritePLYHeader(ref StreamWriter writer, int pointsCount)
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
