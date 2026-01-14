using System.Collections;
using System.Collections.Generic;
using Microsoft.MixedReality.Toolkit.UI;
using UnityEngine;

public class ProjectSelection : MonoBehaviour
{
    public List<GameObject> projectButtons;
    public List<string> projectNames;
    public List<ButtonConfigHelper> buttonConfigHelpers;

    [HideInInspector]
    public ServerConexion serverConexion;

    private int currentPage = 0;

    public void LoadProjectNames(string jsonText)
    {
        projectNames = new List<string>(jsonText.Split(','));

        for (int i = 0; i < projectNames.Count; i++)
        {
            if (i == 0)
            {
                projectNames[i] = projectNames[i].Split('"')[3];
            }
            else
            {
                projectNames[i] = projectNames[i].Split('"')[1];
            }
        }

        currentPage = 0;
        SetProjetNames();
    }


    public void SetProjetNames()
    {
        int projectsPerPage = projectButtons.Count;
        for (int i = 0; i < projectButtons.Count; i++)
        {
            int projectIndex = i + currentPage * projectsPerPage;
            if (projectIndex < projectNames.Count)
            {
                buttonConfigHelpers[i].MainLabelText = projectNames[projectIndex];
                projectButtons[i].SetActive(true);
            }
            else
            {
                projectButtons[i].SetActive(false);
            }
        }
    }

    public void NextPage()
    {
        if( (currentPage + 1) * projectButtons.Count < projectNames.Count )
        {
            currentPage++;
        }
        else
        {
            currentPage = 0;
        }
        SetProjetNames();
    }

    public void PreviousPage()
    {
        if( currentPage == 0 )
        {
            currentPage = Mathf.CeilToInt((float)projectNames.Count / projectButtons.Count) - 1;
        }
        else
        {
            currentPage--;
        }
        
        SetProjetNames();
    }

    public void SelectProject(int buttonIndex)
    {
        int projectIndex = buttonIndex + currentPage * projectButtons.Count;
        if (projectIndex < projectNames.Count)
        {
            string selectedProject = projectNames[projectIndex];
            Debug.Log("Selected Project: " + selectedProject);
            serverConexion.projectName = selectedProject;
            serverConexion.StartCoroutine( serverConexion.RequestFromServer(ServerRequestType.loadProject));
        }
    }
}
