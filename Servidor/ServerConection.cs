using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Net;
using System.Threading;
using System.Runtime.InteropServices;
using System.IO;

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

            Console.WriteLine("Handshake server listening on port 8080");

            while (true)
            {
                HttpListenerContext context = listener.GetContext(); // bloqueante
                ThreadPool.QueueUserWorkItem(_ => HandleRequest(context));
            }
        }

        static void HandleRequest(HttpListenerContext context)
        {
            try
            {
                if (context.Request.HttpMethod != "GET" || !CheckForRequest(context.Request.Url.AbsolutePath))
                {
                    context.Response.StatusCode = 404;
                    context.Response.Close();
                    return;
                }

                string jsonResponse = ProccesRequest(context.Request);
                byte[] buffer = Encoding.UTF8.GetBytes(jsonResponse);

                context.Response.ContentType = "application/json";
                context.Response.ContentLength64 = buffer.Length;
                context.Response.StatusCode = 200;

                context.Response.OutputStream.Write(buffer, 0, buffer.Length);
                Console.WriteLine("BIM2XR server responded to" + context.Request);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Handshake error: " + ex.Message);
            }
            finally
            {
                context.Response.OutputStream.Close();
            }
        }

        static private string ListProjects()
        {
            string pathToRevitdata = revitDataDirectoryLinux;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                pathToRevitdata = revitDataDirectoryWindows;
            }

            List<string> proyects = FileReader.GetAllSubfoldersInFolder(pathToRevitdata);
            if (proyects.Count > 0)
            {
                StringBuilder jsonBuilder = new StringBuilder();
                jsonBuilder.Append("{ \"projects\": [");
                for (int i = 0; i < proyects.Count; i++)
                {
                    string proyectName = System.IO.Path.GetFileName(proyects[i]);
                    jsonBuilder.AppendFormat("\"" + proyectName + "\"");
                    if (i < proyects.Count - 1)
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
            {
                return "{ \"status\": \"ok\", \"server\": \"BIM2XR\", \"version\": \"1.0\" }";
            }

            if (path == "/listProjects")
            {
                return ListProjects();
            }

            if (path == "/loadProject")
            {
                return LoadProyect(request);
            }

            return "{ \"status\": \"error\", \"message\": \"Unknown request\" }";
        }

        private static bool CheckForRequest(string requestType)
        {
            if (requestType == "/handshake")
            {
                return true;
            }

            if (requestType == "/listProjects")
            {
                return true;
            }

            if (requestType == "/loadProject")
            {
                return true;
            }

            return false;
        }

        private static string LoadProyect(HttpListenerRequest request)
        {
            string proyectName = request.QueryString["proyectName"];

            if (string.IsNullOrEmpty(proyectName))
            {
                return "{ \"status\": \"error\", \"message\": \"proyectName missing\" }";
            }

            string basePath = revitDataDirectoryLinux;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                basePath = revitDataDirectoryWindows;
            }

            string fullPath = System.IO.Path.Combine(basePath, proyectName);

            return "{ " +
                   "\"status\": \"ok\", " +
                   "\"proyect\": \"" + proyectName + "\", " +
                   "\"path\": \"" + fullPath.Replace("\\", "/") + "\"" +
                   " }";
        }
    }


}