using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Servidor.ServerRequests
{
    internal class ProccesPointRequest
    {
        public static void Run(HttpListenerContext context)
        {
            string projectName = context.Request.QueryString["projectName"];
            string modelName = context.Request.QueryString["fileName"];

            string basePath = ServerConection.revitDataDirectoryLinux;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                basePath = ServerConection.revitDataDirectoryWindows;
            }

            string filePath = Path.Combine(basePath, projectName, "RegistryPoints", modelName);
            byte[] bytes = BuildPointBinaryFromPLY(filePath);
            context.Response.ContentType = "application/octet-stream";
            context.Response.ContentLength64 = bytes.Length;
            context.Response.OutputStream.Write(bytes, 0, bytes.Length);
            context.Response.OutputStream.Flush();

            return;
        }

        public static byte[] BuildPointBinaryFromPLY(string plyFilePath)
        {
            var points = new List<List<double>>();
            var normals = new List<List<double>>();
            FileReader.ReadBinaryPlyFile(plyFilePath, points, normals);

            int numPoints = points.Count;
            int numDimensions = 3;

            using MemoryStream ms = new MemoryStream();
            using BinaryWriter bw = new BinaryWriter(ms);

            // Header
            bw.Write(numPoints);
            bw.Write(numDimensions);

            // Points
            for (int i = 0; i < numPoints; i++)
            {
                bw.Write(points[i][0]);
                bw.Write(points[i][1]);
                bw.Write(points[i][2]);
            }

            // Normals
            for (int i = 0; i < numPoints; i++)
            {
                bw.Write(normals[i][0]);
                bw.Write(normals[i][1]);
                bw.Write(normals[i][2]);
            }

            return ms.ToArray();
        }
    }
}
