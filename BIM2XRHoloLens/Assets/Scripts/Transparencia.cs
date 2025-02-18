using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Transparencia : MonoBehaviour
{
    public List<Material> materialsToChange; // Lista de materiales a modificar.
    public int alphaDecrement = 30; // Cantidad de alfa a restar.

    private Dictionary<Material, Color> originalColors; // Para almacenar los colores originales.

    private void Awake()
    {
        // Almacenamos los colores originales de los materiales al inicio.
        originalColors = new Dictionary<Material, Color>();
        foreach (Material material in materialsToChange)
        {
            if (material.HasProperty("_Color"))
            {
                originalColors[material] = material.color;
            }
            else if (material.HasProperty("_BaseColor"))
            {
                originalColors[material] = material.GetColor("_BaseColor");
            }
        }
    }

    public void ReduceTransparency()
    {
        foreach (Material material in materialsToChange)
        {
            if (material.HasProperty("_Color") || material.HasProperty("_BaseColor"))
            {
                // Obtén el color del material.
                Color color = material.HasProperty("_Color") ? material.color : material.GetColor("_BaseColor");

                // Resta 50 al alfa y lo asegura dentro del rango 0-255.
                float newAlpha = Mathf.Clamp(color.a * 255 - alphaDecrement, 0, 255) / 255f;

                // Actualiza el color con el nuevo alfa.
                color.a = newAlpha;
                if (material.HasProperty("_Color"))
                {
                    material.color = color;
                }
                else if (material.HasProperty("_BaseColor"))
                {
                    material.SetColor("_BaseColor", color);
                }

                // Mensaje para confirmar el cambio.
                UnityEngine.Debug.Log($"Material '{material.name}' actualizado. Nuevo alfa: {color.a * 255}");
            }
            else
            {
                UnityEngine.Debug.LogWarning($"El material '{material.name}' no tiene propiedades de color compatibles.");
            }
        }
    }

    private void OnApplicationQuit()
    {
        // Restauramos los colores originales al salir del modo Play.
        foreach (var kvp in originalColors)
        {
            Material material = kvp.Key;
            Color originalColor = kvp.Value;

            if (material.HasProperty("_Color"))
            {
                material.color = originalColor;
            }
            else if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", originalColor);
            }
        }

        UnityEngine.Debug.Log("Colores originales restaurados.");
    }
}
