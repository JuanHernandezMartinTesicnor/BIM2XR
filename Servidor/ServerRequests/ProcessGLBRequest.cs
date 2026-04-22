using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Servidor.ServerRequests
{
    internal class ProcessGLBRequest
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

            string filePath = Path.Combine(basePath, projectName, "GLBFiles", modelName);
            SendGLBFileHttp(context, filePath);
            return;
        }

        public static void SendGLBFileHttp(HttpListenerContext context, string filePath)
        {
            string projectName = context.Request.QueryString["projectName"];
            string fileName = context.Request.QueryString["fileName"];

            string basePath = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? ServerConection.revitDataDirectoryWindows
                : ServerConection.revitDataDirectoryLinux;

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
    }
}
