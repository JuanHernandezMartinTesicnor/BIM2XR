using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NoteScript : MonoBehaviour
{
    public TextMeshProUGUI noteText;
    public TextMeshProUGUI titleText;
    public NoteSpawner spawner;

    void Start()
    {
        transform.LookAt(Camera.main.transform);
        CreateTitle();
    }

    public void CreateTitle()
    {
        titleText.text = System.DateTime.Now.ToString("dd/MM/yyyy");
    }

    public void WriteNote()
    {
        spawner.StartEditing(this);
    }

    public void CloseNote()
    {
        noteText.text.Replace("|", "/");
        spawner.StopEditing(this);
        spawner.allNotes.Remove(this);
        spawner.SaveNotes();
        Destroy(gameObject);
    }

    // Métodos para el manager
    public void SetText(string text)
    {
        noteText.text = text;
    }

    public string GetText()
    {
        return noteText.text;
    }

    public NoteData GetNoteData()
    {
        NoteData data = new NoteData();
        data.date = titleText.text;
        data.noteText = noteText.text;
        //hay que hacer lo de culture invariant para evitar problemas con los decimales
        string x = transform.position.x.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string y = transform.position.y.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string z = transform.position.z.ToString(System.Globalization.CultureInfo.InvariantCulture);
        data.position = $"{x},{y},{z}";
        string rx = transform.rotation.eulerAngles.x.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string ry = transform.rotation.eulerAngles.y.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string rz = transform.rotation.eulerAngles.z.ToString(System.Globalization.CultureInfo.InvariantCulture);
        data.rotation = $"{rx},{ry},{rz}";        
        return data;
    }
}
