using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Servidor.ServerRequests
{
    internal class LoadProjectRequest
    {
        public static string Run(HttpListenerRequest request)
        {
            string projectName = request.QueryString["projectName"];

            if (string.IsNullOrEmpty(projectName))
            {
                return "{ \"status\": \"error\", \"message\": \"projectName missing\" }";
            }

            string basePath = ServerConection.revitDataDirectoryLinux;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                basePath = ServerConection.revitDataDirectoryWindows;
            }

            string fullPath = System.IO.Path.Combine(basePath, projectName);

            return "{ " +
                   "\"status\": \"ok\", " +
                   "\"project\": \"" + projectName + "\", " +
                   "\"path\": \"" + fullPath.Replace("\\", "/") + "\"" +
                   " }";
        }
    }
}
