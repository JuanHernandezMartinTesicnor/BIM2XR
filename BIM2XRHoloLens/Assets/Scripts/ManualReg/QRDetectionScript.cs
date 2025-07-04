using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Vuforia;

public class QRDetectionScript : MonoBehaviour
{   
    private TrackableBehaviour mTrackableBehaviour;// Componente de Vuforia para manejar la detección de marcadores
    public string nextSceneName = "HologramOffice"; // Nombre de la escena que se cargará al detectar el marcador QR
    private bool isDetected = false; // Indicador para asegurar que la escena solo se cargue una vez al detectar el QR
    public float initialDelay = 1.0f; // Retraso inicial antes de activar la detección del QR, en segundos

    void Start()
    {   // Inicia el proceso de inicialización del tracker con un retraso
        StartCoroutine(InitializeTracker());
    }

    private IEnumerator InitializeTracker()
    {   // Espera el tiempo de retraso inicial especificado para detectar el QR si ya se está mirando en el instante inicial.
        yield return new WaitForSeconds(initialDelay);
        // Intenta obtener el componente TrackableBehaviour (para detectar el QR)
        mTrackableBehaviour = GetComponent<TrackableBehaviour>();
        if (mTrackableBehaviour)
        {   // Registra un método que se llamará cuando cambie el estado de detección del QR
            mTrackableBehaviour.RegisterOnTrackableStatusChanged(OnTrackableStatusChanged);

            // Verifica el estado inicial del marcador para ver si ya está detectado
            var status = mTrackableBehaviour.CurrentStatus;
            if (status == TrackableBehaviour.Status.TRACKED ||
                status == TrackableBehaviour.Status.DETECTED ||
                status == TrackableBehaviour.Status.EXTENDED_TRACKED)
            {   // Si el QR ya está detectado, llama al método de procesamiento de detección
                OnTrackingFound();
            }
        }
    }

    private void OnDestroy()
    {   // Desregistra el evento de cambio de estado al destruir el objeto
        if (mTrackableBehaviour)
        {
            mTrackableBehaviour.UnregisterOnTrackableStatusChanged(OnTrackableStatusChanged);
        }
    }

    private void OnTrackableStatusChanged(TrackableBehaviour.StatusChangeResult statusChangeResult)
    {   // Verifica si el marcador QR ha sido detectado y asegura que el procesamiento
        // solo se haga una vez (utilizando el indicador `isDetected`)
        if ((statusChangeResult.NewStatus == TrackableBehaviour.Status.TRACKED ||
             statusChangeResult.NewStatus == TrackableBehaviour.Status.DETECTED ||
             statusChangeResult.NewStatus == TrackableBehaviour.Status.EXTENDED_TRACKED) &&
            !isDetected)
        {
            OnTrackingFound();
        }
    }
    //Si detecta el QR ...
    private void OnTrackingFound()
    {   // Marca el QR como detectado y lanza el proceso para cargar la nueva escena
        if (!isDetected)
        {
            isDetected = true;
            StartCoroutine(WaitAndLoadScene());
        }
    }
    //Acción tras detectar el QR.
    private IEnumerator WaitAndLoadScene()
    {
        // Esperar 7 segundos antes de cargar la nueva escena
        yield return new WaitForSeconds(7);
        // Carga la escena especificada en `nextSceneName`
        SceneManager.LoadScene(nextSceneName);
    }
}







