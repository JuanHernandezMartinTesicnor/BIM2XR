using Microsoft.MixedReality.Toolkit.UI;
using Microsoft.MixedReality.Toolkit.Input;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class PrintButtonLabel : MonoBehaviour
{
    private List<ButtonConfigHelper> buttonHelpers = new List<ButtonConfigHelper>();
    private ButtonConfigHelper lastClickedHelper;

    public string CurrentSelectedButton { get; private set; }

    // Material rojo para iconos
    private Material redIconMaterial;

    void Start()
    {
        // Cargar material rojo para iconos desde Resources
        redIconMaterial = Resources.Load<Material>("Materiales/Rojo");
        if (redIconMaterial == null)
            Debug.LogError("[PrintButtonLabel] No se encontró el material 'Rojo' en Resources/Materiales");

        var helpers = GetComponentsInChildren<ButtonConfigHelper>(true);
        Debug.Log($"[PrintButtonLabel] Detectados {helpers.Length} ButtonConfigHelper dentro de {gameObject.name}");

        foreach (var helper in helpers)
        {
            if (helper == null) continue;

            buttonHelpers.Add(helper);

            // 1) Asignar material al BackPlate
            AssignBackPlateMaterial(helper);

            // 2) Handler de puntero (raycast, air tap)
            var pointerHandler = helper.GetComponent<ButtonPointerHandler>();
            if (pointerHandler == null)
                pointerHandler = helper.gameObject.AddComponent<ButtonPointerHandler>();
            pointerHandler.Initialize(this, helper);

            // 3) Handler de pulsación directa con la mano (Interactable)
            var interactable = helper.GetComponent<Interactable>();
            if (interactable != null)
            {
                interactable.OnClick.AddListener(() =>
                {
                    OnButtonClicked(helper);
                });
            }
        }
    }

    private void AssignBackPlateMaterial(ButtonConfigHelper helper)
    {
        string label = helper.MainLabelText;
        if (string.IsNullOrEmpty(label)) return;

        Material mat = Resources.Load<Material>("Materiales/" + label);
        if (mat == null) return;

        Transform quadT = helper.transform.Find("BackPlate/Quad");
        if (quadT == null)
        {
            foreach (Transform child in helper.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.ToLower().Contains("quad"))
                {
                    quadT = child;
                    break;
                }
            }
        }

        if (quadT != null)
        {
            var renderer = quadT.GetComponent<Renderer>();
            if (renderer != null)
            {
                var mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    mats[i] = mat;
                renderer.sharedMaterials = mats;
            }
        }
    }

    public void OnButtonClicked(ButtonConfigHelper helper)
    {
        if (helper == null) return;

        // Guardar nombre en variable interna
        CurrentSelectedButton = helper.MainLabelText;
        Debug.Log($"[PrintButtonLabel] CurrentSelectedButton = {CurrentSelectedButton}");

        // Restaurar colores del botón anterior
        if (lastClickedHelper != null && lastClickedHelper != helper)
        {
            SetButtonIconAndTextColor(lastClickedHelper, Color.white);
        }

        // Aplicar rojo al botón pulsado
        SetButtonIconAndTextColor(helper, Color.red);

        lastClickedHelper = helper;
    }

    private void SetButtonIconAndTextColor(ButtonConfigHelper helper, Color color)
    {
        if (helper == null) return;

        Transform iconAndText = helper.transform.Find("IconAndText");
        if (iconAndText == null) return;

        // Cambiar color del TextMeshPro
        var textMeshPros = iconAndText.GetComponentsInChildren<TextMeshPro>(true);
        foreach (var tmp in textMeshPros)
        {
            tmp.color = color;
        }

        // Cambiar color del icono usando MaterialPropertyBlock
        foreach (Transform child in iconAndText)
        {
            var renderer = child.GetComponent<Renderer>();
            if (renderer != null && redIconMaterial != null)
            {
                var mpb = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(mpb);
                if (color == Color.red)
                {
                    // Al pulsar, usamos el material rojo
                    mpb.SetColor("_Color", Color.red);
                }
                else
                {
                    // Restaurar blanco
                    mpb.SetColor("_Color", Color.white);
                }
                renderer.SetPropertyBlock(mpb);
            }
        }
    }

    // Handler para raycast
    public class ButtonPointerHandler : MonoBehaviour, IMixedRealityPointerHandler
    {
        private PrintButtonLabel parent;
        private ButtonConfigHelper helper;

        public void Initialize(PrintButtonLabel parentScript, ButtonConfigHelper helperRef)
        {
            parent = parentScript;
            helper = helperRef;
        }

        public void OnPointerUp(MixedRealityPointerEventData eventData) { }
        public void OnPointerDown(MixedRealityPointerEventData eventData) { }
        public void OnPointerDragged(MixedRealityPointerEventData eventData) { }

        public void OnPointerClicked(MixedRealityPointerEventData eventData)
        {
            parent?.OnButtonClicked(helper);
        }
    }
}
