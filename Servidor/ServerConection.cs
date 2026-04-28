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
using Servidor.ServerRequests;

namespace Servidor
{

    internal class ServerConection
    {
        static public string revitDataDirectoryLinux = "../../RevitData";
        static public string revitDataDirectoryWindows = "../../../../RevitData";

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
                    ProcessGLBRequest.Run(context);
                    return;
                }

                if (requestType == "/getPointFile")
                {
                    ProccesPointRequest.Run(context);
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

        private static string ProccesRequest(HttpListenerRequest request)
        {
            string path = request.Url.AbsolutePath;

            if (path == "/handshake")
                return HandShakeRequest.Run();

            if (path == "/listProjects")
                return ListProjetsRquest.Run();

            if (path == "/loadProject")
                return LoadProjectRequest.Run(request);

            if (path == "/getQRData")
                return GetQRDataRequest.Run(request);

            if (path == "/getGLBList")
                return GetGlbListRequest.Run(request);

            if (path == "/getPointFileList")
                return GetPointFileListRequest.Run(request);

            if (path == "/getRoomCenters")
                return GetRoomCentersRequest.Run(request);

            if (path == "/login")
                return LogRequest.Run(request);

            if (path == "/getNotes")
                return GetNotesRequest.Run(request);

            if (path == "/setNotes")
                return SetNotesRequest.Run(request);

            Console.WriteLine("request deconocida");
            return "{ \"status\": \"error\", \"message\": \"Unknown request\" }";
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

            if (requestType == "/getNotes")
                return true;

            if (requestType == "/setNotes")
                return true;

            return false;
        }
    }
}