using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ToggleInteractionButton : MonoBehaviour
{
    public SphereInterator leftInteractor;
    public SphereInterator rightInteractor;

    private ButtonElements _buttonConfigHelper;
    private bool _isInteractionActive = false;
    

    // Start is called before the first frame update
    void Start()
    {
        _buttonConfigHelper = GetComponent<ButtonElements>();
    }

    public void ToggleInteraction()
    {
        _isInteractionActive = !_isInteractionActive;
        leftInteractor.isInteractionActive = _isInteractionActive;
        rightInteractor.isInteractionActive= _isInteractionActive;

        if (_isInteractionActive)
        {
            _buttonConfigHelper.buttonText.text = "Desactivar Interaccion";
            _buttonConfigHelper.togleIndicator.SetActive(true);
        }
        else
        {
            _buttonConfigHelper.buttonText.text = "Activar Interaccion";
            _buttonConfigHelper.togleIndicator.SetActive(false);
        }
            
    }
}
