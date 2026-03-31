using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NoteScipt : MonoBehaviour
{
    public TextMeshProUGUI noteText;
    public TextMeshProUGUI titleText;
    private TouchScreenKeyboard keyboard;
    private bool isWriting = false;

    void Update()
    {
        if (keyboard != null && isWriting)
        {
            noteText.text = keyboard.text;

            if (!keyboard.active)
            {
                isWriting = false;
                keyboard = null;
            }
        }
    }

    public void Start()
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
        if (keyboard != null)
        {
            keyboard.active = false;
            keyboard = null;
        }

        isWriting = true;
        
        keyboard = TouchScreenKeyboard.Open(
            noteText.text,
            TouchScreenKeyboardType.Default,
            false,
            true,
            false,
            false
        );
    }

    public void CloseNote()
    {
        Destroy(gameObject);
    }
}
