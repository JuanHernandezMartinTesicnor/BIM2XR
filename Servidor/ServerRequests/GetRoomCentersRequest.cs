using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Servidor.ServerRequests
{
    internal class GetRoomCentersRequest
    {
        public static string Run(HttpListenerRequest request)
        {
            string projectName = request.QueryString["projectName"];
            string basePath = ServerConection.revitDataDirectoryLinux;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                basePath = ServerConection.revitDataDirectoryWindows;
            }

            string registryFolderPath = Path.Combine(basePath, projectName, "RoomsData");


            List<string> pointFiles = FileReader.GetAllFilesInFolder(registryFolderPath);


            StringBuilder json = new StringBuilder();
            json.Append("{ \"pointFiles\": [");

            for (int pointFileIndex = 0; pointFileIndex < pointFiles.Count; pointFileIndex++)
            {
                Console.WriteLine("puntos leidos del PLY: " + pointFiles[pointFileIndex]);
                List<List<double>> allPoints = new List<List<double>>();
                List<List<double>> allNormals = new List<List<double>>();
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
    }
}
