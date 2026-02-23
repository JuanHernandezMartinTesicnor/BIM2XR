using System.Collections;
using System.Collections.Generic;
//using Microsoft.MixedReality.Toolkit.UI;
using UnityEngine;

public class ProjectSelection : MonoBehaviour
{
    public List<GameObject> projectButtons;
    public List<string> projectNames;
    private List<ButtonElements> buttonElements;

    [HideInInspector]
    public ServerConexion serverConexion;

    private int currentPage = 0;


    public void Start()
    {
        buttonElements = new List<ButtonElements>();
        foreach (GameObject button in projectButtons)
        {
            buttonElements.Add(button.GetComponent<ButtonElements>());
        }
    }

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
                buttonElements[i].buttonText.text = projectNames[projectIndex];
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
            serverConexion.StartProjectLoad(selectedProject);
        }
    }

    public void BackToProjectSelection()
    {
        gameObject.SetActive(true);
    }
}
