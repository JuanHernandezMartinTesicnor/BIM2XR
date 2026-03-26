using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PhaseButtons : MonoBehaviour
{
    public LayerButtons layerButtons;
    public ButtonsManager buttonsManager;
    public GameObject phaseButtonPrefab;
    [HideInInspector]
    public List<GameObject> models = new List<GameObject>();
    public List<GameObject> phaseButtons = new List<GameObject>();
    public float buttonOffset = 0.04f;
    public float buttonHeight = 0.04f;

    public PlaySounds playSounds;


    public void CreatePhaseButtons(List<GameObject> iModels)
    {
        models = iModels;

        float xOffsetToCenter = (models.Count - 1) * buttonOffset / 2.0f;
        print("xOffsetToCenter: " + xOffsetToCenter);

        // Limpiar la lista de botones
        if (layerButtons != null)
        {
            for (int i = 0; i < phaseButtons.Count; i++)
            {
                Destroy(phaseButtons[i]);
            }
            phaseButtons.Clear();
        }

        // Crear botones para cada fase
        for (int i = 0; i < models.Count; i++)
        {
            Vector3 offset = new Vector3((i * buttonOffset) - xOffsetToCenter, buttonHeight, 0);
            CreatePhaseButton(models[i], offset);
        }

        ChooseLayer(phaseButtons[phaseButtons.Count-1].GetComponent<PhaseButton>().model);
        phaseButtons[phaseButtons.Count-1].GetComponent<PhaseButton>().toggledIndicator.SetActive(true);
    }

    public void ToogleShowPhaseButtons()
    {
        ToggleButtons();
        CheckModels();
    }

    public void CreatePhaseButton(GameObject model, Vector3 offset)
    {
        // Crear un nuevo boton
        GameObject phaseButton = Instantiate(phaseButtonPrefab, transform.position, transform.rotation);
        phaseButton.transform.SetParent(transform);
        phaseButton.transform.localPosition = offset;

        PhaseButton phaseButScript = phaseButton.AddComponent<PhaseButton>();
        phaseButScript.toggledIndicator = phaseButton.GetComponent<ButtonElements>().togleIndicator;
        phaseButton.GetComponent<ButtonElements>().buttonEvents.WhenSelect.AddListener(phaseButScript.ShowPhase);

        // Cambiar el nombre del boton
        phaseButton.name = model.name + "Button";

        // asignar el modelo al boton
        PhaseButton layerButton1 = phaseButton.GetComponent<PhaseButton>();
        layerButton1.model = model;
        layerButton1.PhaseButtons = this;

        // Cambiar el texto del boton
        phaseButton.GetComponent<ButtonElements>().buttonText.text = model.name;

        // Anadir el boton a la lista de botones
        layerButton1.model.SetActive(false);
        layerButton1.toggledIndicator.SetActive(false);

        // Aniadir el evento al interactable de sonido al boton
        phaseButton.GetComponent<ButtonElements>().buttonEvents.WhenSelect.AddListener(playSounds.PlayButtonPressSound);

        phaseButtons.Add(phaseButton);

        phaseButton.SetActive(false);
    }

    public void ChooseLayer(GameObject model)
    {
        // Ocultar todos los modelos
        for (int i = 0; i < models.Count; i++)
        {
            models[i].SetActive(false);
            phaseButtons[i].GetComponent<PhaseButton>().toggledIndicator.SetActive(false);
        }

        List<GameObject> phaseObjectList = GetChildGameObjects(model);
        layerButtons.CreateLayerButtons(phaseObjectList);

        // Mostrar el modelo seleccionado
        model.SetActive(true);
    }

    public void ToggleButtons()
    {
        buttonsManager.ToggleHighlightButton(this.gameObject);

        foreach (GameObject button in phaseButtons)
        {
            button.SetActive(!button.activeSelf);
        }
    }

    public void ToggleButton(GameObject model, PhaseButton button)
    {
        model.SetActive(!model.activeSelf);
        //add toggled indicator to the button.
        button.toggledIndicator.SetActive(model.activeSelf);
    }

    public void CheckModels()
    {
        for (int i = 0; i < models.Count; i++)
        {
            phaseButtons[i].GetComponent<PhaseButton>().toggledIndicator.SetActive(models[i].activeSelf);
        }
    }


    List<GameObject> GetChildGameObjects(GameObject parent)
    {
        List<GameObject> children = new List<GameObject>();
        for (int i = 0; i < parent.transform.childCount; i++)
        {
            children.Add(parent.transform.GetChild(i).gameObject);
        }
        return children;
    }
}
