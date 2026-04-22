using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Servidor.ServerRequests
{
    internal class GetGlbListRequest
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
    }
}
