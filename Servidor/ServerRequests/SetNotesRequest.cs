using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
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

            string notesDir = Path.Combine(basePath, projectName, "NotesData");
            string notesFilePath = Path.Combine(notesDir, "NotesData.json");

            try
            {
                // Asegurar carpeta
                Directory.CreateDirectory(notesDir);

                // Leer JSON desde query
                string json = request.QueryString["notesData"];

                Console.WriteLine("RAW JSON RECEIVED:");
                Console.WriteLine(json);

                if (string.IsNullOrEmpty(json))
                {
                    return "{ \"status\": \"error\", \"message\": \"No notes received\" }";
                }

                try
                {
                    JsonDocument.Parse(json);
                }
                catch
                {
                    return "{ \"status\": \"error\", \"message\": \"Invalid JSON\" }";
                }

                File.WriteAllText(notesFilePath, json);
                return "{ \"status\": \"success\", \"message\": \"Notes saved\" }";
            }
            catch (Exception ex)
            {
                Console.WriteLine("ERROR SetNotes: " + ex.Message);
                return "{ \"status\": \"error\", \"message\": \"Failed to save notes\" }";
            }
        }
    }
}
