using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Net;
using System.Threading;
using System.Runtime.InteropServices;
using System.IO;
using System.Diagnostics;

namespace Servidor
{

    internal class ServerConection
    {
        static private string revitDataDirectoryLinux = "../../RevitData";
        static private string revitDataDirectoryWindows = "../../../../RevitData";

        public static void StartHandshakeServer()
        {
            HttpListener listener = new HttpListener();

            // Escucha en TODOS los interfaces
            listener.Prefixes.Add("http://+:8080/");
            listener.Start();

            Console.WriteLine("server listening");

            string pathToUserData = revitDataDirectoryLinux;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                pathToUserData = revitDataDirectoryWindows;
            }
            pathToUserData = Path.Combine(pathToUserData, "Users.json");
            //Console.WriteLine("User data path: " + pathToUserData);
            UserManager.ReadUsersFromJson(pathToUserData);
            //UserManager.ShowUsers();

            while (true)
            {
                HttpListenerContext context = listener.GetContext(); // bloqueante
                ThreadPool.QueueUserWorkItem(_ => HandleRequest(context));
            }
        }

        static void HandleRequest(HttpListenerContext context)
        {
            string requestType = context.Request.Url.AbsolutePath;

            try
            {
                if (context.Request.HttpMethod != "GET" || !CheckForRequest(requestType))
                {
                    context.Response.StatusCode = 404;
                    context.Response.Close();
                    return;
                }

                if (requestType == "/getGLBFile")
                {
                    ProccesGlbRequest(context);
                    return;
                }

                if (requestType == "/getPointFile")
                {
                    ProccesPointRequest(context);
                    return;
                }

                string jsonResponse = ProccesRequest(context.Request);
                byte[] buffer = Encoding.UTF8.GetBytes(jsonResponse);
                context.Response.ContentType = "application/json";
                context.Response.ContentLength64 = buffer.Length;
                context.Response.StatusCode = 200;
                context.Response.OutputStream.Write(buffer, 0, buffer.Length);

                Console.WriteLine("BIM2XR server responded to" + requestType);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Request error: " + ex.Message);
            }
            finally
            {
                context.Response.OutputStream.Close();
            }
        }

        private static void ProccesPointRequest(HttpListenerContext context)
        {
            string projectName = context.Request.QueryString["projectName"];
            string modelName = context.Request.QueryString["fileName"];

            string basePath = revitDataDirectoryLinux;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                basePath = revitDataDirectoryWindows;
            }

            string filePath = Path.Combine(basePath, projectName, "RegistryPoints", modelName);
            byte[] bytes = BuildPointBinaryFromPLY(filePath);
            context.Response.ContentType = "application/octet-stream";
            context.Response.ContentLength64 = bytes.Length;
            context.Response.OutputStream.Write(bytes, 0, bytes.Length);
            context.Response.OutputStream.Flush();

            return;
        }

        private static void ProccesGlbRequest(HttpListenerContext context)
        {
            string projectName = context.Request.QueryString["projectName"];
            string modelName = context.Request.QueryString["fileName"];

            string basePath = revitDataDirectoryLinux;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                basePath = revitDataDirectoryWindows;
            }

            string filePath = Path.Combine(basePath, projectName, "GLBFiles", modelName);
            SendGLBFileHttp(context, filePath);
            return;
        }

        public static void SendGLBFileHttp(HttpListenerContext context, string filePath)
        {
            string projectName = context.Request.QueryString["projectName"];
            string fileName = context.Request.QueryString["fileName"];

            string basePath = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? revitDataDirectoryWindows
                : revitDataDirectoryLinux;

            string glbPath = Path.Combine(basePath, projectName, "GLBFiles", fileName);

            if (!File.Exists(glbPath))
            {
                context.Response.StatusCode = 404;
                return;
            }

            byte[] fileData = File.ReadAllBytes(glbPath);

            context.Response.ContentType = "model/gltf-binary";
            context.Response.ContentLength64 = fileData.Length;

            context.Response.OutputStream.Write(fileData, 0, fileData.Length);
            context.Response.OutputStream.Flush();
        }

        static private string ListProjects()
        {
            string pathToRevitdata = revitDataDirectoryLinux;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                pathToRevitdata = revitDataDirectoryWindows;
            }

            List<string> projects = FileReader.GetAllSubfoldersInFolder(pathToRevitdata);
            projects = FileReader.ChangePathToNames(projects);
            projects = UserManager.FilterProjectList(projects);

            if (projects.Count > 0)
            {
                StringBuilder jsonBuilder = new StringBuilder();
                jsonBuilder.Append("{ \"projects\": [");
                
                for (int i = 0; i < projects.Count; i++)
                {
                    jsonBuilder.AppendFormat("\"" + projects[i] + "\"");
                    if (i < projects.Count - 1)
                    {
                        jsonBuilder.Append(", ");
                    }
                }
                jsonBuilder.Append("] }");
                return jsonBuilder.ToString();
            }
            return "{ \"status\": \"vacio\"}";
        }

        private static string ProccesRequest(HttpListenerRequest request)
        {
            string path = request.Url.AbsolutePath;

            if (path == "/handshake")
                return "{ \"status\": \"ok\", \"server\": \"BIM2XR\", \"version\": \"1.0\" }";

            if (path == "/listProjects")
                return ListProjects();

            if (path == "/loadProject")
                return LoadProject(request);

            if (path == "/getQRData")
                return GetQRData(request);

            if (path == "/getGLBList")
                return GetGLBList(request);

            if (path == "/getPointFileList")
                return GetPointFileList(request);

            if (path == "/getRoomCenters")
                return GetRoomCenters(request);

            if (path == "/login")
                return LogRequest(request);

            Console.WriteLine("request deconocida");
            return "{ \"status\": \"error\", \"message\": \"Unknown request\" }";
        }

        private static String LogRequest(HttpListenerRequest request)
        {
            string username = request.QueryString["username"];
            string password = request.QueryString["password"];

            Console.WriteLine("Login attempt: " + username + " " + password);

            if ( UserManager.IsValidUser(username, password) )
            {
                UserManager.Log(username, password);
                return "{ \"status\": \"ok\", \"message\": \"Login successful\" }";
            }


            return "{ \"status\": \"error\", \"message\": \"Invalid username or password\" }";
        }

        private static string GetRoomCenters(HttpListenerRequest request)
        {
            string projectName = request.QueryString["projectName"];
            string basePath = revitDataDirectoryLinux;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                basePath = revitDataDirectoryWindows;
            }

            string registryFolderPath = Path.Combine(basePath, projectName, "RoomsData");


            List<string> pointFiles = FileReader.GetAllFilesInFolder(registryFolderPath);


            StringBuilder json = new StringBuilder();
            json.Append("{ \"pointFiles\": [");

            for (int pointFileIndex = 0; pointFileIndex < pointFiles.Count; pointFileIndex++)
            {
                Console.WriteLine("puntos leidos del PLY: " + pointFiles[pointFileIndex]);
                List<List<double>> allPoints = new List<List<double>>();
                List<List<double>> allNormals =new List<List<double>>();
                FileReader.ReadBinaryPlyFile(pointFiles[pointFileIndex], allPoints, allNormals);
                List<double> currRoomCenter = HololensConection.GetRoomCenter(allPoints);
                json.Append("{ \"fileName\": \"")
                    .Append(Path.GetFileName(pointFiles[pointFileIndex]))
                    .Append("\", \"center\": { \"px\": ")
                    .Append(currRoomCenter[0].ToString().Replace(",", "."))
                    .Append(", \"py\": ")
                    .Append(currRoomCenter[1].ToString().Replace(",", "."))
                    .Append(", \"pz\": ")
                    .Append(currRoomCenter[2].ToString().Replace(",", "."))
                    .Append(" } }");

                if (pointFileIndex < pointFiles.Count - 1)
                    json.Append(", ");
            }

            json.Append("] }");

            return json.ToString();
        }

        private static string GetPointFileList(HttpListenerRequest request)
        {
            string projectName = request.QueryString["projectName"];

            if (string.IsNullOrEmpty(projectName))
            {
                return "{ \"status\": \"error\", \"message\": \"Missing projectName\" }";
            }

            string basePath = revitDataDirectoryLinux;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                basePath = revitDataDirectoryWindows;
            }

            string registryFolderPath = Path.Combine(basePath, projectName, "RegistryPoints");
            if (string.IsNullOrEmpty(registryFolderPath))
            {
                return "{ \"status\": \"error\", \"message\": \"Registry folder not found\" }";
            }

            List<string> pointFileNames = FileReader.GetAllFilesInFolder(registryFolderPath);

            StringBuilder json = new StringBuilder();
            json.Append("{ \"pointFiles\": [");

            for (int i = 0; i < pointFileNames.Count; i++)
            {
                pointFileNames[i] = Path.GetFileName(pointFileNames[i]);
                Console.WriteLine(pointFileNames[i]);
                json.Append("\"").Append(pointFileNames[i]).Append("\""); 
                if (i < pointFileNames.Count - 1)
                    json.Append(",");
            }

            json.Append("] }");


            return json.ToString();
        }

        private static string GetGLBList(HttpListenerRequest request)
        {
            string projectName = request.QueryString["projectName"];

            if (string.IsNullOrEmpty(projectName))
            {
                return "{ \"status\": \"error\", \"message\": \"Missing projectName\" }";
            }

            string basePath = revitDataDirectoryLinux;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                basePath = revitDataDirectoryWindows;
            }

            string glbFolderPath = Path.Combine(basePath, projectName, "GLBFiles");
            if (string.IsNullOrEmpty(glbFolderPath))
            {
                return "{ \"status\": \"error\", \"message\": \"GLB folder not found\" }";
            }

            List<string> glbFiles = FileReader.GetAllFilesInFolder(glbFolderPath);

            StringBuilder json = new StringBuilder();
            json.Append("{ \"models\": [");

            for (int i = 0; i < glbFiles.Count; i++)
            {
                glbFiles[i] = Path.GetFileName(glbFiles[i]);
                Console.WriteLine(glbFiles[i]);
                json.Append("\"").Append(glbFiles[i]).Append("\"");
                if (i < glbFiles.Count - 1)
                    json.Append(",");
            }

            json.Append("] }");


            return json.ToString();
        }

        private static string GetQRData(HttpListenerRequest request)
        {
            string projectName = request.QueryString["projectName"];

            if (string.IsNullOrEmpty(projectName))
            {
                return "{ \"status\": \"error\", \"message\": \"Missing projectName\" }";
            }

            string basePath = revitDataDirectoryLinux;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                basePath = revitDataDirectoryWindows;
            }

            string qrFilePath = Path.Combine(basePath, projectName, "QRData", "QRData.txt");

            if (!File.Exists(qrFilePath))
            {
                return "{ \"status\": \"error\", \"message\": \"QR file not found\" }";
            }

            try
            {
                string[] lines = File.ReadAllLines(qrFilePath);

                if (lines.Length < 6)
                {
                    return "{ \"status\": \"error\", \"message\": \"Invalid QR file format\" }";
                }

                string json =
                    "{ " +
                    "\"px\": " + lines[0].Trim().Replace(",", ".") + ", " +
                    "\"py\": " + lines[1].Trim().Replace(",", ".") + ", " +
                    "\"pz\": " + lines[2].Trim().Replace(",", ".") + ", " +
                    "\"rx\": " + lines[3].Trim().Replace(",", ".") + ", " +
                    "\"ry\": " + lines[4].Trim().Replace(",", ".") + ", " +
                    "\"rz\": " + lines[5].Trim().Replace(",", ".") +
                    " }";

                return json;
            }
            catch (Exception ex)
            {
                Console.WriteLine("QR error: " + ex.Message);
                return "{ \"status\": \"error\", \"message\": \"QR processing failed\" }";
            }
        }

        private static bool CheckForRequest(string requestType)
        {
            if (requestType == "/handshake")
                return true;

            if (requestType == "/listProjects")
                return true;

            if (requestType == "/loadProject")
                return true;

            if (requestType == "/getQRData")
                return true;

            if (requestType == "/getGLBList")
                return true;

            if (requestType == "/getGLBFile")
                return true;

            if (requestType == "/getPointFileList")
                return true;

            if (requestType == "/getPointFile")
                return true;
            
            if (requestType == "/getRoomCenters")
                return true;

            if (requestType == "/login")
                return true;

            return false;
        }

        private static string LoadProject(HttpListenerRequest request)
        {
            string projectName = request.QueryString["projectName"];

            if (string.IsNullOrEmpty(projectName))
            {
                return "{ \"status\": \"error\", \"message\": \"projectName missing\" }";
            }

            string basePath = revitDataDirectoryLinux;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                basePath = revitDataDirectoryWindows;
            }

            string fullPath = System.IO.Path.Combine(basePath, projectName);

            return "{ " +
                   "\"status\": \"ok\", " +
                   "\"project\": \"" + projectName + "\", " +
                   "\"path\": \"" + fullPath.Replace("\\", "/") + "\"" +
                   " }";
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