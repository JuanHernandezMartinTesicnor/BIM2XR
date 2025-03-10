using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Microsoft.MixedReality.Toolkit.UI;

public class LayerButtons : MonoBehaviour
{
    public GameObject layerButtonPrefab;
    private List<GameObject> models;
    private List<GameObject> layerButtons;
    public float buttonOffset = 0.05f;

    public void CreatePhaseButtons( List<GameObject> modelsIn )
    {
        layerButtons = new List<GameObject>();
        models = modelsIn;

        Vector3 position = transform.position;

        // Crear botones para cada fase
        for (int i = 0; i <= models.Count; i++)
        {
            Vector3 buttonPos = position + new Vector3(i * buttonOffset, 0, 0);
            CreatePhaseButton( models[i], position );	
        }
    }


    public void CreatePhaseButton( GameObject model, Vector3 position )
    {
        // Crear un nuevo boton
        GameObject layerButton = Instantiate(layerButtonPrefab, position, transform.rotation);

        // Cambiar el nombre del boton
        layerButton.name = model.name + "Button";

        // asignar el modelo al boton
        LayerButton layerButton1 = layerButton.GetComponent<LayerButton>();
        layerButton1.model = model;
        layerButton1.layerButtons = this;

        // Cambiar el texto del boton
        layerButton.GetComponent<ButtonConfigHelper>().MainLabelText = model.name;

        // Anadir el boton a la lista de botones
        layerButtons.Add(layerButton);
    }

    public void ShowLayer( GameObject model )
    {
        // Ocultar todos los modelos
        foreach (GameObject currModel in models)
        {
            currModel.SetActive(false);
        }

        // Mostrar el modelo seleccionado
        model.SetActive(true);
    }
}
