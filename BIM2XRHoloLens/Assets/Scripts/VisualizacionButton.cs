using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VisualizacionButton : MonoBehaviour
{
    public GameObject[] buttonsToShow; // Botones a mostrar en la primera pulsación
    public GameObject[] buttonsToHide; // Botones a ocultar en la segunda pulsación

    public Material[] materialsToChange; // Materiales cuyo Rendering Mode se cambiará
    private Dictionary<Material, string> originalModes = new Dictionary<Material, string>(); // Almacena los modos originales

    private bool isFirstClick = true; // Bandera para alternar entre la primera y segunda pulsación

    // Método llamado al presionar el botón
    public void Mostrar()
    {
        if (isFirstClick)
        {
            // Mostrar botones y cambiar materiales a Fade
            foreach (GameObject button in buttonsToShow)
            {
                button.SetActive(true);
            }

            foreach (Material mat in materialsToChange)
            {
                if (!originalModes.ContainsKey(mat)) // Guardar el modo original si aún no está guardado
                {
                    originalModes.Add(mat, mat.GetTag("RenderType", false));
                }
                ChangeRenderingMode(mat, "Fade");
            }
        }
        else
        {
            // Ocultar botones y restaurar materiales
            foreach (GameObject button in buttonsToHide)
            {
                button.SetActive(false);
            }

            foreach (Material mat in materialsToChange)
            {
                if (originalModes.ContainsKey(mat)) // Restaurar el modo original
                {
                    ChangeRenderingMode(mat, originalModes[mat]);
                }
            }
        }

        // Cambiar el estado de la bandera
        isFirstClick = !isFirstClick;
    }

    // Método auxiliar para cambiar el Rendering Mode
    private void ChangeRenderingMode(Material material, string mode)
    {
        switch (mode)
        {
            case "Opaque":
                material.SetFloat("_Mode", 0);
                material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                material.SetInt("_ZWrite", 1);
                material.DisableKeyword("_ALPHABLEND_ON");
                material.DisableKeyword("_ALPHATEST_ON");
                material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                material.renderQueue = -1;
                break;

            case "Fade":
                material.SetFloat("_Mode", 2);
                material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetInt("_ZWrite", 0);
                material.DisableKeyword("_ALPHATEST_ON");
                material.EnableKeyword("_ALPHABLEND_ON");
                material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                material.renderQueue = 3000;
                break;

            default:
                UnityEngine.Debug.LogWarning("Modo desconocido: " + mode);
                break;
        }
    }

    // Restaurar materiales al salir del Play en Unity
    private void OnDisable()
    {
        foreach (Material mat in materialsToChange)
        {
            if (originalModes.ContainsKey(mat))
            {
                ChangeRenderingMode(mat, originalModes[mat]); // Restaurar el modo original
            }
        }
    }
}



