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
            userNameInput.text = "";
            passwordInput.text = "";
            Debug.Log("Login failed");
        }
    }
}