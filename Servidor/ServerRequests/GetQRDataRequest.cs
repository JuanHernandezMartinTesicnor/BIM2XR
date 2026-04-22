using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Servidor.ServerRequests
{
    internal class GetQRDataRequest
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
    }
}
