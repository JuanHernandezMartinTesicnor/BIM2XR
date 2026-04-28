using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Servidor.ServerRequests
{
    internal class SetNotesRequest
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
            }

            try
            {
                Console.WriteLine("Received notes: " + request.QueryString["notesData"]);
                return "success: " + request.QueryString["notesData"];
            }
            catch (Exception ex)
            {

                return "error: " + ex.Message;
            }
        }

        private string getNoteLine(string jsonNote)
        {
            //convert into the format "date|position|rotation|noteText"
            //get date from the "\"date\": \"" + date + "\", " +
            string date = jsonNote.Split('"')[3];
            string position = jsonNote.Split('"')[7];
            string rotation = jsonNote.Split('"')[11];
            string noteText = jsonNote.Split('"')[15];

            string noteLine = date + "|" + position + "|" + rotation + "|" + noteText;
            return noteLine;
        }
    }
}
