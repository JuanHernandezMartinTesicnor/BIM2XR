using System.Collections;
using TMPro;
using UnityEngine;

public class LogInText : MonoBehaviour
{
    public DataReceiver dataReceiver;
    public bool isTest = false;
    public string testUserName;
    public string testPassword;

    //public TMP_InputField userNameInput;
    //public TMP_InputField passwordInput;
    public TextMeshPro userNameInput;
    public TextMeshPro passwordInput;

    public ServerConexion serverConexion;

    private TouchScreenKeyboard keyboard;

    private bool isUserName = true;

    void Update()
    {
        if (keyboard != null)
        {
            if (isUserName)
                userNameInput.text = keyboard.text;
            else
                passwordInput.text = keyboard.text;

            if (keyboard.status == TouchScreenKeyboard.Status.Done ||
                keyboard.status == TouchScreenKeyboard.Status.Canceled)
            {
                keyboard = null; // liberar referencia
            }
        }
    }

    void Start()
    {
        if (isTest)
        {
            //userNameInput.text = testUserName;
            //passwordInput.text = testPassword;
            userNameInput.text = testUserName;
            passwordInput.text = testPassword;
        }
    }

    public void LoginFromButton()
    {
        StartCoroutine(LogIn());
    }

    IEnumerator LogIn()
    {
        string userName = userNameInput.text;
        string password = passwordInput.text;

        serverConexion.username = userName;
        serverConexion.password = password;

        yield return serverConexion.RequestFromServer(ServerRequestType.login);

        string response = serverConexion.textResponse;

        if (response.Contains("Login successful"))
        {
            Debug.Log("Login successful");
            dataReceiver.StartListeningOnline();
            gameObject.SetActive(false);
        }
        else
        {
            userNameInput.text = "usuario";
            passwordInput.text = "comtraseña";
            Debug.Log("Login failed");
        }
    }

    public void ChangeUserName()
    {
        userNameInput.text = "";
        isUserName = true;
        keyboard = TouchScreenKeyboard.Open
        (
            userNameInput.text,               // texto inicial
            TouchScreenKeyboardType.Default,
            false,   // autocorrect
            false,   // multiline
            false,   // secure (password)
            false    // alert
        );
    }

    public void ChangePassword()
    {
        passwordInput.text = "";
        isUserName = false;
        keyboard = TouchScreenKeyboard.Open
        (
            userNameInput.text,               // texto inicial
            TouchScreenKeyboardType.Default,
            false,   // autocorrect
            false,   // multiline
            false,   // secure (password)
            false    // alert
        );
    }
}