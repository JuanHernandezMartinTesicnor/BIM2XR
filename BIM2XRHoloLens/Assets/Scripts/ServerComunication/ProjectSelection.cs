using System.Collections;
using System.Collections.Generic;
using Microsoft.MixedReality.Toolkit.UI;
using UnityEngine;

public class ProjectSelection : MonoBehaviour
{
    public List<GameObject> projectButtons;
    public List<string> projectNames;
    public List<ButtonConfigHelper> buttonConfigHelpers;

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

        SetProjetNames(0);
    }


    public void SetProjetNames(int pageIndex)
    {
        int projectsPerPage = projectButtons.Count;
        for (int i = 0; i < projectButtons.Count; i++)
        {
            int projectIndex = i + pageIndex * projectsPerPage;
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
}
