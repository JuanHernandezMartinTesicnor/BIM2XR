using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LayerButtons : MonoBehaviour
{
    public ButtonsManager buttonsManager;
    public GameObject layerButtonPrefab;
    [HideInInspector]
    public List<GameObject> models = new List<GameObject>();
    public List<GameObject> layerButtons = new List<GameObject>();
    public float buttonOffset = 0.04f;
    public float buttonHeight = 0.04f;
    public bool toggleMode = false;
    public PlaySounds playSounds;


    public void CreateLayerButtons(List<GameObject> iModels)
    {
        models = iModels;

        float xOffsetToCenter = (models.Count - 1) * buttonOffset / 2.0f;

        // Limpiar la lista de botones
        if (layerButtons != null)
        { 
            for (int i = 0; i < layerButtons.Count; i++)
            {
                Destroy(layerButtons[i]);
            }
            layerButtons.Clear();
        }

        // Crear botones para cada fase
        for (int i = 0; i < models.Count; i++)
        {
            Vector3 offset = new Vector3((i * buttonOffset) - xOffsetToCenter, buttonHeight, 0);
            CreateLayerButton(models[i], offset);
        }
    }

    public void ToogleShowLayerButtons()
    {
        ToggleButtons();
        CheckModels();
    }

    public void CreateLayerButton(GameObject model, Vector3 offset)
    {
        // Crear un nuevo boton
        GameObject layerButton = Instantiate(layerButtonPrefab, transform.position, transform.rotation);
        LayerButton layerButScript = layerButton.AddComponent<LayerButton>();
        layerButScript.toggledIndicator = layerButton.GetComponent<ButtonElements>().togleIndicator;
        layerButton.GetComponent<ButtonElements>().buttonEvents.WhenSelect.AddListener(layerButScript.ShowLayer);
        layerButton.transform.SetParent(transform);
        layerButton.transform.localPosition = offset;

        // Cambiar el nombre del boton
        layerButton.name = model.name + "Button";

        // asignar el modelo al boton
        LayerButton layerButton1 = layerButton.GetComponent<LayerButton>();
        layerButton1.model = model;
        layerButton1.layerButtons = this;

        // Cambiar el texto del boton
        layerButton.GetComponent<ButtonElements>().buttonText.text = model.name;

        // aniadir el evento al interactable de sonido al boton
        layerButton.GetComponent<ButtonElements>().buttonEvents.WhenSelect.AddListener(playSounds.PlayButtonPressSound);

        // Anadir el boton a la lista de botones
        layerButtons.Add(layerButton);

        layerButton1.toggleMode = toggleMode;
        if (toggleMode)
        {
            layerButton1.toggledIndicator.SetActive(layerButton1.model.activeSelf);
        }
        else
        {
            layerButton1.toggledIndicator.SetActive(false);
        }

        layerButton.SetActive(false);
    }

    public void ChooseLayer(GameObject model)
    {
        // Ocultar todos los modelos
        for (int i = 0; i < models.Count; i++)
        {
            models[i].SetActive(false);
            layerButtons[i].GetComponent<LayerButton>().toggledIndicator.SetActive(false);
        }

        // Mostrar el modelo seleccionado
        model.SetActive(true);
    }

    public void ToggleButtons()
    {
        buttonsManager.ToggleHighlightButton(this.gameObject);

        foreach (GameObject button in layerButtons)
        {
            button.SetActive(!button.activeSelf);
        }
    }

    public void ToggleButton(GameObject model, LayerButton button)
    {
        model.SetActive(!model.activeSelf);
        //add toggled indicator to the button.
        button.toggledIndicator.SetActive(model.activeSelf);
    }

    public void CheckModels()
    {
        for (int i = 0; i < models.Count; i++)
        {
            layerButtons[i].GetComponent<LayerButton>().toggledIndicator.SetActive(models[i].activeSelf);
        }
    }
}
