using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Servidor.ServerRequests
{
    internal class GetNotesRequest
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

            string notesFolderPath = Path.Combine(basePath, projectName, "NotesData", "NotesData.txt");

            if (!File.Exists(notesFolderPath))
            {
                //if no folder exist, create it, create also the NotesData.txt empty
                Directory.CreateDirectory(Path.Combine(basePath, projectName, "NotesData"));
                File.Create(notesFolderPath).Close();
                return "{ \"status\": \"success\", \"message\": \"Notes folder created\" }";
            }

            try
            {
                string[] lines = File.ReadAllLines(notesFolderPath);

                if(lines.Length == 0)
                {
                    return "{ \"status\": \"success\", \"message\": \"No notes found\" }";
                }

                string json = "{ \"notes\": [";

                foreach (string line in lines)
                {
                    json += GetJsonNote(line) + ",";
                }

                if (lines.Length > 0)
                {
                    json = json.TrimEnd(','); // Remove the last comma
                }

                json += "] }";

                return json;
            }
            catch (Exception ex)
            {
                Console.WriteLine("QR error: " + ex.Message);
                return "{ \"status\": \"error\", \"message\": \"QR processing failed\" }";
            }
        }

        private static string GetJsonNote(string note)
        {
            //note data have the format: "date|position|rotation|noteText"
            string date = note.Split('|')[0];
            string position = note.Split('|')[1];
            string rotation = note.Split('|')[2];
            string noteText = note.Split('|')[3];

            string json =
                "{ " +
                "\"date\": \"" + date + "\", " +
                "\"position\": \"" + position + "\", " +
                "\"rotation\": \"" + rotation + "\", " +
                "\"noteText\": \"" + noteText + "\"" +
                " }";

            return json;
        }
    }
}

