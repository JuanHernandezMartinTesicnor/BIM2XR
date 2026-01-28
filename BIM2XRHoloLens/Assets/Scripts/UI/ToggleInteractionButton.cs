using Microsoft.MixedReality.Toolkit.UI;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ToggleInteractionButton : MonoBehaviour
{
    public SphereInterator leftInteractor;
    public SphereInterator rightInteractor;
    public GameObject toggleIndicator;

    private ButtonConfigHelper _buttonConfigHelper;
    private bool _isInteractionActive = false;
    

    // Start is called before the first frame update
    void Start()
    {
        _buttonConfigHelper = GetComponent<ButtonConfigHelper>();
    }

    public void ToggleInteraction()
    {
        _isInteractionActive = !_isInteractionActive;
        leftInteractor.isInteractionActive = _isInteractionActive;
        rightInteractor.isInteractionActive= _isInteractionActive;

        if (_isInteractionActive)
        {
            _buttonConfigHelper.MainLabelText = "Desactivar Interaccion";
            toggleIndicator.SetActive(true);
        }
        else
        {
            _buttonConfigHelper.MainLabelText = "Activar Interaccion";
            toggleIndicator.SetActive(false);
        }
            
    }
}
