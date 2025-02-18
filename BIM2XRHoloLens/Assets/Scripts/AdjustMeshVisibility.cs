using Microsoft.MixedReality.Toolkit;
using Microsoft.MixedReality.Toolkit.SpatialAwareness;
using UnityEngine;
//Oculta las mallas de triángulos que generan MRTK para el posicionamiento de hologramas.
public class AdjustMeshVisibility : MonoBehaviour
{   
    void Start()
    {
        // Obtén el observador de mallas
        var spatialAwarenessSystem = MixedRealityToolkit.Instance.GetService<IMixedRealitySpatialAwarenessSystem>();
        if (spatialAwarenessSystem != null)
        {
            foreach (var observer in spatialAwarenessSystem.GetObservers())
            {
                if (observer is IMixedRealitySpatialAwarenessMeshObserver meshObserver)
                {
                    // Ajusta la visibilidad de las mallas
                    meshObserver.DisplayOption = SpatialAwarenessMeshDisplayOptions.None; // Oculta las mallas
                    
                }
            }
        }
    }
}
