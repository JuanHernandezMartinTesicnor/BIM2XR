using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GoBackToMainMenu : MonoBehaviour
{
    public GameObject mainMenu;
    public GameObject currentMenu;

    public void GoBack()
    {
        mainMenu.SetActive(true);
        currentMenu.SetActive(false);
    }
}
