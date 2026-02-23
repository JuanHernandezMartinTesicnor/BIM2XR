using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LogOutScript : MonoBehaviour
{
    public GameObject logInUI;
    public GameObject selectProjectUI;

    public void LogOut()
    {
        logInUI.SetActive(true);
        selectProjectUI.SetActive(false);
    }
}
