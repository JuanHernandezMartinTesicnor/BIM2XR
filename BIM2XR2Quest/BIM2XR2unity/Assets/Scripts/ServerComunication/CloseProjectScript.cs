using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CloseProjectScript : MonoBehaviour
{
    public DataReceiver dataReceiver;
    public bool isOnline;

    public GameObject ServerSelectionUI;
    public GameObject ProjectSelectionUI;

    public List<GameObject> appUIButtons;

    public void CloseProject()
    {
        //dataReceiver.ResetScene();

        if(isOnline)
        {
            ProjectSelectionUI.SetActive(true);
        }
        else
        {
            ServerSelectionUI.SetActive(true);
        }

        foreach (GameObject button in appUIButtons)
        {
            button.SetActive(false);
        }
    }
}
