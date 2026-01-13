using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Net;
using System.Threading;
using System.Runtime.InteropServices;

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

                string jsonResponse = ProccesRequest(context.Request.Url.AbsolutePath);
                byte[] buffer = Encoding.UTF8.GetBytes(jsonResponse);

                context.Response.ContentType = "application/json";
                context.Response.ContentLength64 = buffer.Length;
                context.Response.StatusCode = 200;

                context.Response.OutputStream.Write(buffer, 0, buffer.Length);
                Console.WriteLine("Handshake request served");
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

        static private string ListProyects()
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
                jsonBuilder.Append("{ \"proyects\": [");
                for (int i = 0; i < proyects.Count; i++)
                {
                    string proyectName = System.IO.Path.GetFileName(proyects[i]);
                    jsonBuilder.AppendFormat("{{ \"name\": \"{0}\", \"path\": \"{1}\" }}", proyectName, proyects[i].Replace("\\", "/"));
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

        private static string ProccesRequest(string requestType)
        {
            if (requestType == "/handshake")
            {
                return "{ \"status\": \"ok\", \"server\": \"BIM2XR\", \"version\": \"1.0\" }";
            }

            if (requestType == "/listProyects")
            {
                return ListProyects();
            }

            return "";
        }

        private static bool CheckForRequest( string requestType )
        {
            if(requestType == "/handshake")
            {
                return true;
            }

            if (requestType == "/listProyects")
            {
                return true;
            }

            return false;
        }
    }
}