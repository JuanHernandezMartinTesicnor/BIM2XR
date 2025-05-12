using System;
using System.IO;
using UnityEngine;
using System.Globalization;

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

    private void ExportPerformanceMetrics(ref RegistrationManager manager, string filePath)
    {
        StreamWriter writer = new StreamWriter(filePath);

        UInt32[] RANSACTimes = manager.GetRANSACExecTimes();
        UInt32 ICPTime = manager.GetICPExecTime();
        float[] fitness = manager.GetFitnessResults();
        UInt32[] downsampleSizes = manager.GetDownsamplingSizes();
        string zero = (0.0f).ToString();
        int candidateCount = manager.GetCandidateCount();
        UInt32 timeSum = ICPTime;
        float speedUp = 0.0f;

        writer.Write($"Room number;Points;");

        for (int j = 0; j < downsampleSizes.Length; j++)
        {
            writer.Write($"RANSAC Time [{downsampleSizes[j]}] (ms);");
        }

        writer.Write($"ICP Time (ms);Fitness; ICP Fitness\n");

        for (int i = 0; i < candidateCount; i++)
        {
            writer.Write($"{i};{manager.GetCandidatePCD(i).Length};");

            for (int j = 0; j < downsampleSizes.Length; j++)
            {
                int id = i + j * candidateCount;
                writer.Write($"{RANSACTimes[id]};");
                timeSum += RANSACTimes[id];
            }

            if (i == manager.GetSelectedCandidate())
            {
                writer.Write($"{ICPTime};{fitness[i]};{manager.GetICPFitness()}\n");
            }
            else
            {
                writer.Write($"{zero};{fitness[i]};{zero}\n");
            }
        }

        speedUp = (float)timeSum / (float)manager.GetRegistrationTime();

        writer.WriteLine($"Target PCD;{manager.GetTargetPCD().Length}");
        writer.WriteLine($"Regular grid size (m);{manager.GetGridSize()}");
        writer.WriteLine($"Total time (ms);{manager.GetRegistrationTime()}");
        writer.WriteLine($"Sum of all times (ms);{timeSum}");
        writer.WriteLine($"Multithreading speed up;{speedUp}");

        writer.Close();
    }

    private void ExportPointCloud(ref Vector3[] pcd, string filePath, Matrix4x4 transformMatrix)
    {
        StreamWriter writer = new StreamWriter(filePath, false, System.Text.Encoding.UTF8);
        
        WritePLYHeader(ref writer, pcd.Length);

        for (int i = 0; i < pcd.Length; i++)
        {
            Vector3 point = transformMatrix.MultiplyPoint(pcd[i]);
            string line = string.Format(CultureInfo.InvariantCulture, "{0} {1} {2}", point.x, point.y, point.z);
            writer.WriteLine(line);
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
