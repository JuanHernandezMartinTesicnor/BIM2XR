using System.Collections;
using System.Collections.Generic;
using Oculus.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ButtonElements : MonoBehaviour
{
    public Image BackplateImage;
    public TextMeshPro buttonText;
    public GameObject togleIndicator;
    public Color activeColor;
    public Color inactiveColor;
    public InteractableUnityEventWrapper buttonEvents;
    public Renderer iconRenderer;
}
