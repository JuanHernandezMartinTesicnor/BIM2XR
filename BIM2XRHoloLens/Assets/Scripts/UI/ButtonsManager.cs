using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ButtonsManager : MonoBehaviour
{
    public GameObject buttonsParent;
    public List<GameObject> buttons;

    public void ToggleButtons()
    {
        buttonsParent.SetActive(!buttonsParent.activeSelf);
    }
}
