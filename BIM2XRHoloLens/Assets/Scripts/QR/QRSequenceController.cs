using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using Microsoft.MixedReality.QR;

public class QRSequenceController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The final model you want to place (your machine/3D object)")]
    public GameObject finalModel;

    [Tooltip("The prefab that will appear over the QR for a few seconds (e.g., a green frame)")]
    public GameObject qrFeedbackPrefab;

    [Header("Configuration")]
    [Tooltip("Time the prefab keeps tracking the QR before fixing the position")]
    public float trackingDuration = 3.0f;

    [Header("Debug")]
    public TextMesh debugText;

    // Internal variables
    private bool isScanning = false;
    private bool calibrationInProgress = false;
    private bool permissionGranted = false;
    private DataReceiver dataReceiver;
    private QRDataReceiver qrDataReceiver;
    private Queue<Action> mainThreadActions = new Queue<Action>();
    private DateTimeOffset scanStartTime;

    private QRCodeWatcher qrWatcher;
    private Dictionary<Guid, QRCode> qrCodesList = new Dictionary<Guid, QRCode>();

    async void Start()
    {
        if (Application.isEditor) return;

        dataReceiver = finalModel.GetComponent<DataReceiver>();
        qrDataReceiver = dataReceiver.qrDataReceiver;

        if (!QRCodeWatcher.IsSupported())
        {
            Log("QR not supported.");
            return;
        }

        var status = await QRCodeWatcher.RequestAccessAsync();
        permissionGranted = (status == QRCodeWatcherAccessStatus.Allowed);

        if (permissionGranted)
        {
            SetupQR();
            Log("System ready. Press button.");
        }
        else Log("Permission denied.");
    }

    // --- METHOD FOR THE BUTTON ---
    public void StartSequence()
    {
        if (Application.isEditor)
        {
            Debug.Log("[EDITOR] Sequence started (Simulation)");
            return;
        }

        // Visual reset: Hide the final model
        dataReceiver.HideModels();
        calibrationInProgress = false;

        if (!permissionGranted || isScanning) return;

        // Store start time to filter past events and clear qr list
        scanStartTime = DateTimeOffset.Now;
        qrCodesList.Clear();

        try
        {
            isScanning = true;
            qrWatcher.Start();
            Log("Scanning...");
        }
        catch (Exception e) { Log("Error: " + e.Message); }
    }

    private void SetupQR()
    {
        qrWatcher = new QRCodeWatcher();
        qrWatcher.Added += (s, e) => OnQRFound(e.Code);
        qrWatcher.Updated += (s, e) => OnQRFound(e.Code);
        qrWatcher.Removed += (s, e) => {
            if (qrCodesList.ContainsKey(e.Code.Id)) qrCodesList.Remove(e.Code.Id);
        };
    }

    private void OnQRFound(Microsoft.MixedReality.QR.QRCode qrCode)
    {
        if (!isScanning || qrCode.LastDetectedTime < scanStartTime) return;

        Log("QR Found. Starting calibration...");

        lock (mainThreadActions)
        {
            mainThreadActions.Enqueue(() =>
            {
                if (qrCodesList.ContainsKey(qrCode.Id))
                {
                    qrCodesList[qrCode.Id] = qrCode;
                }
                else
                {
                    qrCodesList.Add(qrCode.Id, qrCode);
                    // It is a new QR. If we are not calibrating yet, start now.
                    if (!calibrationInProgress)
                    {
                        StartCoroutine(CalibrationSequence(qrCode));
                    }
                }
            });
        }
    }

    private IEnumerator CalibrationSequence(Microsoft.MixedReality.QR.QRCode qrCode)
    {
        calibrationInProgress = true;

        // STEP A: Instantiate the feedback Prefab
        GameObject feedbackObj = null;

        if (qrFeedbackPrefab != null)
        {
            feedbackObj = Instantiate(qrFeedbackPrefab, new Vector3(0, 0, 0), Quaternion.identity);
            // Assign the ID so it starts tracking the QR immediately
            feedbackObj.GetComponent<SpatialGraphNodeTracker>().Id = qrCode.SpatialGraphNodeId;
            // Assign the QR so the object can be rendered
            feedbackObj.GetComponent<QRCodeRenderer>().qrCode = qrCode;
        }

        // STEP B: Wait X seconds while the prefab follows the QR
        float timer = trackingDuration;
        Log($"Calibrating...");
        while (timer > 0)
        {
            timer -= Time.deltaTime;
            yield return null;
        }

        // STEP C: Apply transformation to the Final Model
        isScanning = false;
        qrWatcher.Stop();
        Debug.Log("Stop scanning");

        if (finalModel != null && feedbackObj != null)
        {
            // Get the final position where the prefab ended up
            Vector3 qrPos = feedbackObj.transform.position;
            Quaternion qrRot = feedbackObj.transform.rotation;

            // Apply the offsets
            Quaternion finalRot = qrRot * Quaternion.Inverse(Quaternion.Euler(qrDataReceiver.QRRotation));
            Vector3 finalPos = qrPos - (finalRot * qrDataReceiver.QRPosition);

            finalModel.transform.SetPositionAndRotation(finalPos, finalRot);
            // TODO: Should we show all available models??
            dataReceiver.ShowAllModels();

            Log("Position Locked!");
        }

        // STEP D: Cleanup and Reset
        if (feedbackObj != null)
        {
            Destroy(feedbackObj);
        }
        calibrationInProgress = false;

        // Mark the a room has been chosed
        // TODO: We should also mark what room was chosed
        RoomChosed.Chosed = true;

        // The system remains idle (isScanning is already false) waiting for a new click
        Log("Ready for new sequence.");
    }

    void Update()
    {
        lock (mainThreadActions)
        {
            while (mainThreadActions.Count > 0) mainThreadActions.Dequeue().Invoke();
        }
    }

    private void OnDestroy()
    {
        if (qrWatcher != null && !Application.isEditor)
        {
            qrWatcher.Stop(); qrWatcher = null;
        }
    }

    private void Log(string msg)
    {
        Debug.Log(msg);
        if (debugText != null) debugText.text = msg;
    }
}