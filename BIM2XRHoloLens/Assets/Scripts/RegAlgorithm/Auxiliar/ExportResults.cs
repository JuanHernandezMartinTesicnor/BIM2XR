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
            Debug.Log("ERROR: No hay ningun resultado que exportar!");
            return;
        }

        string date = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
        string targetPath = Application.persistentDataPath + "/target-" + date + ".ply";
        string candidatePath = Application.persistentDataPath + "/candidate-" + date + ".ply";
        string performancePath = Application.persistentDataPath + "/performance-" + date + ".csv";

        Vector3[] targetPoints, targetNormals, candidatePoints, candidateNormals;

        manager.GetTargetPCD(out targetPoints, out targetNormals);
        manager.GetCandidatePCD(selectedCandidate, out candidatePoints, out candidateNormals);
        Matrix4x4 transformMatrix = manager.GetTransformMatrix();

        ExportPointCloud(ref targetPoints, ref targetNormals, targetPath, Matrix4x4.identity);

        ExportPointCloud(ref candidatePoints, ref candidateNormals, candidatePath, transformMatrix);

        ExportPerformanceMetrics(ref manager, performancePath);

        Debug.Log("Results exported successfully");
    }

    private void ExportPerformanceMetrics(ref RegistrationManager manager, string filePath)
    {
        StreamWriter writer = new StreamWriter(filePath);

        UInt32[] RANSACTimes = manager.GetRANSACExecTimes();
        UInt32 ICPTime = manager.GetICPExecTime();
        float[] fitness = manager.GetFitnessResults();
        double[] downsampleSizes = manager.GetDownsamplingSizes();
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
            writer.Write($"{i};{manager.GetCandidateSize(i)};");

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

        writer.WriteLine($"Target PCD;{manager.GetTargetSize()}");
        writer.WriteLine($"Regular grid size (m);{manager.GetGridSize()}");
        writer.WriteLine($"Total time (ms);{manager.GetRegistrationTime()}");
        writer.WriteLine($"Sum of all times (ms);{timeSum}");
        writer.WriteLine($"Multithreading speed up;{speedUp}");

        writer.Close();
    }

    private void ExportPointCloud(ref Vector3[] points, ref Vector3[] normals, string filePath, Matrix4x4 transformMatrix)
    {
        var utf8WithoutBom = new System.Text.UTF8Encoding(false);
        StreamWriter writer = new StreamWriter(filePath, false, utf8WithoutBom);
        int pcdSize = points.Length;
        Matrix4x4 flipZ = Matrix4x4.identity;
        flipZ.m22 = -1;
        transformMatrix = flipZ * transformMatrix;
        Matrix4x4 normalTransform = transformMatrix.inverse.transpose;
        
        WritePLYHeader(ref writer, pcdSize);

        for (int i = 0; i < pcdSize; i++)
        {
            Vector3 point = transformMatrix.MultiplyPoint(points[i]);
            Vector3 normal = normalTransform.MultiplyVector(normals[i]).normalized;
            string line = string.Format(CultureInfo.InvariantCulture, "{0} {1} {2} {3} {4} {5}", 
                                        point.x, point.y, point.z, normal.x, normal.y, normal.z);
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
        writer.WriteLine("property float nx");
        writer.WriteLine("property float ny");
        writer.WriteLine("property float nz");
        // End header
        writer.WriteLine("end_header");
    }
}
