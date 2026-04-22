using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Servidor.ServerRequests
{
    internal class ListProjetsRquest
    {
        public static string Run()
        {
            string pathToRevitdata = ServerConection.revitDataDirectoryLinux;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                pathToRevitdata = ServerConection.revitDataDirectoryWindows;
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
    }
}
