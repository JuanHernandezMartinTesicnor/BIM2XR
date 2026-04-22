using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Servidor.ServerRequests
{
    internal class GetPointFileListRequest
    {
        public static string Run(HttpListenerRequest request)
        {
            string projectName = request.QueryString["projectName"];

            if (string.IsNullOrEmpty(projectName))
            {
                return "{ \"status\": \"error\", \"message\": \"Missing projectName\" }";
            }

            string basePath = ServerConection.revitDataDirectoryLinux;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                basePath = ServerConection.revitDataDirectoryWindows;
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
    }
}
