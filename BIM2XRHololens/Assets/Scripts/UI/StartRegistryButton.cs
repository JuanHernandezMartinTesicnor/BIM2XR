using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StartRegistryButton : MonoBehaviour
{
    public RegAlgorithmStateManager regAlgorythm; // Asigna aqu� tu RegAlgorythm
    public float RegistrationDuration = 5.0f;

    public void StartRegistry()
    {
#if ENABLE_WINMD_SUPPORT
        regAlgorythm.InitRegistration();
        Invoke(nameof(EndRegistry), RegistrationDuration);
#endif
    }

    public void EndRegistry()
    {
        regAlgorythm.StartRegistration();
    }
}
