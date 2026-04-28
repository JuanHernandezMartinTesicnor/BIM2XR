using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NoteSpawner : MonoBehaviour
{
    public GameObject notePrefab;
    public DataReceiver dataReceiver;
    private TouchScreenKeyboard keyboard;
    private NoteScript activeNote;
    [HideInInspector]
    public List<NoteScript> allNotes = new List<NoteScript>();

    public void SpawnNewNote()
    {
        Vector3 noteSpawnPoint = transform.position + transform.forward * 0.1f;
        GameObject note = Instantiate(notePrefab, noteSpawnPoint, transform.rotation);
        note.transform.eulerAngles = new Vector3(0, transform.eulerAngles.y, 0);
        note.GetComponent<NoteScript>().spawner = this;
        allNotes.Add(note.GetComponent<NoteScript>());
    }

    public void SpwanNote( string date, string noteText, Vector3 position, Vector3 rotation)
    {
        GameObject note = Instantiate(notePrefab, position, Quaternion.Euler(rotation));
        NoteScript noteScript = note.GetComponent<NoteScript>();
        noteScript.spawner = this;
        noteScript.titleText.text = date;
        noteScript.SetText(noteText);
        allNotes.Add(noteScript);
        SaveNotes();
    }

    void Update()
    {
        if (keyboard == null || activeNote == null) return;

        // Actualizar texto SOLO de la nota activa
        activeNote.SetText(keyboard.text);

        // Si se cierra el teclado
        if (!keyboard.active)
        {
            keyboard = null;
            activeNote = null;
        }
    }

    public void StartEditing(NoteScript note)
    {
        // Cerrar teclado anterior
        if (keyboard != null)
        {
            keyboard.active = false;
            keyboard = null;
        }

        activeNote = note;

        keyboard = TouchScreenKeyboard.Open(
            note.GetText(),
            TouchScreenKeyboardType.Default,
            false,
            true,
            false,
            false
        );
    }

    public void StopEditing(NoteScript note)
    {
        if (activeNote != note) return;

        if (keyboard != null)
        {
            keyboard.active = false;
            keyboard = null;
        }

        activeNote = null;
        SaveNotes();
    }

    public void SaveNotes()
    {
        List<NoteData> notesData = new List<NoteData>();
        foreach (var note in allNotes)
        {
            notesData.Add(note.GetNoteData());
        }
        dataReceiver.StartSendingNotesToServer(notesData);
    }
}
