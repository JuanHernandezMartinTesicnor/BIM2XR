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
        spawner.StopEditing(this);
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
}
