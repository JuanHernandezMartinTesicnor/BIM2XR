using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class NoteData
{
    public string date;
    public string position;
    public string rotation;
    public string noteText;
}

[System.Serializable]
public class NotesWrapper
{
    public List<NoteData> notes;
}

public class NoteReceiver
{
    public ServerConexion serverConexion;

    public string serverIP;
    public int serverPort;
    public NoteSpawner noteSpawner;

    public IEnumerator ReceiveNoteDataFromServer()
    {
        yield return serverConexion.RequestFromServer(ServerRequestType.getNotes);
        string json = serverConexion.textResponse;
        Debug.Log($"Notas recibidas del servidor: {json}");
        
        if(json.Contains("status"))
        {
            Debug.LogWarning("Error al recibir notas: " + json);
            yield break;
        }

        NotesWrapper wrapper = JsonUtility.FromJson<NotesWrapper>(json);

        if (wrapper == null || wrapper.notes == null)
        {
            Debug.LogWarning("No se pudieron parsear las notas");
            yield break;
        }

        foreach (var note in wrapper.notes)
        {
            Vector3 position = ParseVector3(note.position);
            Vector3 rotation = ParseVector3(note.rotation);

            noteSpawner.SpwanNote(
                note.date,
                note.noteText,
                position,
                rotation
            );
        }
    }

    private Vector3 ParseVector3(string value)
    {
        if (string.IsNullOrEmpty(value))
            return Vector3.zero;

        string[] parts = value.Split(',');

        if (parts.Length != 3)
        {
            Debug.LogWarning("Vector mal formado: " + value);
            return Vector3.zero;
        }

        float x = float.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture);
        float y = float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
        float z = float.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture);

        return new Vector3(x, y, z);
    }

    public IEnumerator SendNotesToServer(List<NoteData> notes)
    {
        NotesWrapper wrapper = new NotesWrapper { notes = notes };
        string json = JsonUtility.ToJson(wrapper);
        serverConexion.textResponse = json; // Reutilizamos textResponse para enviar los datos
        yield return serverConexion.RequestFromServer(ServerRequestType.setNotes);
        Debug.Log("Notas enviadas al servidor: " + json);
        Debug.Log("Respuesta del servidor: " + serverConexion.textResponse);
    }
}

