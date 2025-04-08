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

        Vector3[] targetPCD = manager.GetTargetPCD();
        Vector3[] candidatePCD = manager.GetCandidatePCD(selectedCandidate);
        Matrix4x4 transformMatrix = manager.GetTransformMatrix();

        ExportPointCloud(ref targetPCD, targetPath, Matrix4x4.identity);

        ExportPointCloud(ref candidatePCD, candidatePath, transformMatrix);

        ExportPerformanceMetrics(ref manager, performancePath);

        Debug.Log("Results exported successfully");
    }

    private void ExportPointCloud(ref Vector3[] pcd, string filePath, Matrix4x4 transformMatrix)
    {
        StreamWriter writer = new StreamWriter(filePath);

        WritePLYHeader(ref writer, pcd.Length);

        for (int i = 0; i < pcd.Length; i++)
        {
            Vector3 point = transformMatrix.MultiplyPoint(pcd[i]);
            writer.WriteLine(point.x + " " + point.y + " " + point.z);
        }

        writer.Close();
    }

    private void ExportPerformanceMetrics(ref RegistrationManager manager, string filePath)
    {
        StreamWriter writer = new StreamWriter(filePath);

        UInt32[] RANSACTimes = manager.GetRANSACExecTimes();
        UInt32 ICPTime = manager.GetICPExecTime();
        float[] fitness = manager.GetFitnessResults();
        string zero = (0.0f).ToString();

        writer.WriteLine($"Room number;Points;RANSAC Time (ms);ICP Time (ms);Fitness; ICP Fitness");

        for (int i = 0; i < manager.GetCandidateCount(); i++)
        {
            if (i == manager.GetSelectedCandidate())
            {
                writer.WriteLine($"{i};{manager.GetCandidatePCD(i).Length};{RANSACTimes[i]};{ICPTime};{fitness[i]};{manager.GetICPFitness()}");
            }
            else
            {
                writer.WriteLine($"{i};{manager.GetCandidatePCD(i).Length};{RANSACTimes[i]};{zero};{fitness[i]};{zero}");
            }
        }

        writer.WriteLine($"Target PCD;{manager.GetTargetPCD().Length}");
        writer.WriteLine($"Regular grid size (m);{manager.GetGridSize()}");
        writer.WriteLine($"Total time (ms);{manager.GetRegistrationTime()}");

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
