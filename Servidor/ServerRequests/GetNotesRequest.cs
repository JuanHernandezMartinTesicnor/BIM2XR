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
    public class NoteData
    {
        public string date { get; set; }
        public string position { get; set; }
        public string rotation { get; set; }
        public string noteText { get; set; }
    }

    public class NotesWrapper
    {
        public List<NoteData> notes { get; set; }
    }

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

            string notesDir = Path.Combine(basePath, projectName, "NotesData");
            string notesFilePath = Path.Combine(notesDir, "NotesData.json");

            try
            {

                // Crear carpeta si no existe
                Directory.CreateDirectory(notesDir);

                // Si no existe archivo → crear JSON vacío válido
                if (!File.Exists(notesFilePath))
                {
                    var emptyWrapper = new NotesWrapper { notes = new List<NoteData>() };
                    string emptyJson = JsonSerializer.Serialize(emptyWrapper, new JsonSerializerOptions
                    {
                        WriteIndented = true
                    });

                    File.WriteAllText(notesFilePath, emptyJson);
                    return emptyJson;
                }


                // Leer y devolver directamente
                string json = File.ReadAllText(notesFilePath);

                if (string.IsNullOrWhiteSpace(json))
                {
                    // fallback por seguridad
                    return "{ \"notes\": [] }";
                }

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

