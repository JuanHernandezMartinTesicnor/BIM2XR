using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PassthroughCameraSamples;
using ZXing;
using Meta.XR;
using DG.Tweening;
using Oculus.Interaction;
using UnityEngine.UI;
using TMPro;
public class QrCodeDetection : MonoBehaviour
{
    [SerializeField] private WebCamTextureManager webCamManager;
    [SerializeField] private int scanFrameFrequency = 10;
    [SerializeField] private EnvironmentRaycastManager raycastManager;

    
    public ManualRoomSelector manualRoomSelector;
    public DataReceiver dataReceiver;
    public ButtonsManager buttonsManager;
    public DataReceiver model;
    public GameObject holoCamera;
    public float stifness = 0.1f;
    public TextMeshPro qRText;
    public string scaningText = "Buscando codigo QR...";
    public string foundText = "Codigo QR encontrado, centralo y presiona el boton";
    private List<GameObject> activeModels = new List<GameObject>();

    public GameObject founQRBtutton;
    public float zOffset = 0.05f;
    public float yOffset = 0.02f;
    public float xRotation = 10.0f;
    public float animTime = 0.1f;
    private float buttonOriginalYPos = 0.0f;

    public float timeToDetectQR = 1.0f;
    private float qRTimer = 0.0f;

    private BarcodeReader barcodeReader = new BarcodeReader();
    private bool isCameraReady;

    [System.Serializable]
    public struct QrCodeTarget
    {
        public string QrCodeContent;
        public Transform Object;
    }

    [SerializeField] private List<QrCodeTarget> qrCodeTargets = new List<QrCodeTarget>();
    private Dictionary<string, Transform> qrCodeTargetsDic = new Dictionary<string, Transform>();

    // Start is called before the first frame update
    IEnumerator Start()
    {
        buttonOriginalYPos = founQRBtutton.transform.localPosition.y;
        foreach (var qrCodeTarget in qrCodeTargets)
        {
            qrCodeTargetsDic.Add(qrCodeTarget.QrCodeContent, qrCodeTarget.Object);
        }

        while (webCamManager.WebCamTexture == null)
        {
            yield return null;
        }

        isCameraReady = true;
    }

    // Update is called once per frame
    void Update()
    {
        qRTimer += Time.deltaTime;
        if (isCameraReady && Time.frameCount % scanFrameFrequency == 0)
        {
            WebCamTexture webCamTexture = webCamManager.WebCamTexture;

            if (webCamTexture == null || webCamTexture.width <= 16 || webCamTexture.height <= 16)
            {
                return;
            }

            Color32[] camPixels = webCamTexture.GetPixels32();

            Result result = barcodeReader.Decode(camPixels, webCamTexture.width, webCamTexture.height);

            bool qrDetected = false;

            if (result != null)
            {
                if (qrCodeTargetsDic.TryGetValue(result.Text, out Transform obj))
                {
                    HiglightFoundQRButton(true);
                    qRTimer = 0.0f;
                    qrDetected = true;
                    if (qRText.text != foundText)
                    {
                        qRText.text = foundText;
                    }
                }

            }

            if (!qrDetected && qRTimer >= timeToDetectQR)
            {
                HiglightFoundQRButton(false);

                if (qRText.text != scaningText)
                {
                    qRText.text = scaningText;
                }
            }
        }
    }

    private Vector2Int GetQrCodeCenter(ResultPoint[] resultPoints, int textureHeight)
    {
        if (resultPoints == null || resultPoints.Length == 0)
        {
            return Vector2Int.zero;
        }

        float sumX = 0;
        float sumY = 0;

        foreach (var point in resultPoints)
        {
            sumX += point.X;
            sumY += point.Y;
        }

        float x = sumX / resultPoints.Length;
        float y = sumY / resultPoints.Length;

        int centerX = Mathf.RoundToInt(x);
        int centerY = Mathf.RoundToInt(textureHeight - y);

        return new Vector2Int(centerX, centerY);
    }

    private Pose ConvertScreenPointToWorldPoint(Vector2Int screenPoint)
    {
        Ray ray = PassthroughCameraUtils.ScreenPointToRayInWorld(webCamManager.Eye, screenPoint);
        if (raycastManager.Raycast(ray, out EnvironmentRaycastHit hitInfo))
        {
            Pose pose = new Pose(hitInfo.point, Quaternion.FromToRotation(Vector3.up, hitInfo.normal));
            return pose;
        }
        return Pose.identity;
    }


    private int getQRCurrRoom()
    {
        int closestRoomIndex = -1;
        float minDistance = float.MaxValue;
        for (int roomCntrIndx = 0; roomCntrIndx < manualRoomSelector.roomCenters.Count; roomCntrIndx++)
        {
            float distance = Vector3.Distance(manualRoomSelector.roomCenters[roomCntrIndx].transform.position, model.transform.position);
            if (distance < minDistance)
            {
                minDistance = distance;
                closestRoomIndex = roomCntrIndx;
            }
        }

        //print("Closest room index: " + closestRoomIndex);
        return closestRoomIndex;
    }


    public void HiglightFoundQRButton(bool highlight = true)
    {
        Vector3 btnPos = founQRBtutton.transform.localPosition;
        founQRBtutton.GetComponent<PokeInteractable>().enabled = highlight;
        int toHiglithAsInt = highlight ? 0 : 1;
        btnPos.y = buttonOriginalYPos - yOffset * toHiglithAsInt;
        btnPos.z = zOffset * toHiglithAsInt;
        founQRBtutton.transform.DOLocalRotate(new Vector3(-xRotation * toHiglithAsInt, 0, 0), animTime).SetEase(Ease.OutBack);
        founQRBtutton.transform.DOLocalMove(btnPos, animTime).SetEase(Ease.OutBack);



        ButtonElements buttonsElem = founQRBtutton.GetComponent<ButtonElements>();
        Image butonImage = buttonsElem.BackplateImage;
        butonImage.color = highlight ? buttonsElem.activeColor : buttonsElem.inactiveColor;

    }


    public void QRFound()
    {
        /*
        //model.transform.position = Vector3.zero;   // Reset parent before getting the next position. 
        Vector3 nextPosition = model.qrDataReceiver.QRPosition;
        //model.transform.position = holoCamera.transform.position - nextPosition;   // Move the models to our position (camera position)
        model.transform.DOMove(holoCamera.transform.position - nextPosition, stifness);
        model.transform.eulerAngles = model.qrDataReceiver.QRRotation;
        model.transform.position -= new Vector3(0.0f, 1.6f, 0.0f);
        buttonsManager.roomChoosed = true;
        buttonsManager.parentButtonsManager.roomChoosed = true;
        buttonsManager.ResetButtons();
        int QRRoom = getQRCurrRoom();
        dataReceiver.currentRoom = QRRoom;


        if (activeModels.Count == 0)
        {
            model.ShowAllModels();
        }
        else
        {
            model.ShowModels(activeModels);
        }
        */

        /*
        Vector2Int qrCodeCenter = GetQrCodeCenter(result.ResultPoints, webCamTexture.height);
        Pose pose = ConvertScreenPointToWorldPoint(qrCodeCenter);
        Vector3 qrPos = pose.position + qrCodeOffset;
        obj.DOMove(qrPos, stifness);
        obj.DORotateQuaternion(pose.rotation, stifness);
        */

        //obj.SetPositionAndRotation(pose.position, pose.rotation);


        model.transform.position = Vector3.zero;   // Reset parent before getting the next position. 
        model.transform.rotation = Quaternion.identity;   // Reset parent rotation before getting the next position.
        Vector3 nextPosition = model.qrDataReceiver.QRPosition;
        //nextPosition.y += userHeight;
        //cameraTransform.position = nextPosition;
        model.transform.position = holoCamera.transform.position - nextPosition;   // Move the models to our position (camera position)
                                                                                   //model.transform.position -= new Vector3(0.0f, userHeight, 0.0f);
        model.transform.RotateAround(holoCamera.transform.position, Vector3.up, holoCamera.transform.eulerAngles.y);

        dataReceiver.currentRoom = getQRCurrRoom();
        buttonsManager.roomChoosed = true;
        buttonsManager.parentButtonsManager.roomChoosed = true;


        if (activeModels.Count == 0)
        {
            model.ShowAllModels();
        }
        else
        {
            model.ShowModels(activeModels);
        }

    }
}
