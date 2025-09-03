
using UnityEngine;

public class QRButton : MonoBehaviour
{
    public GameObject QRAimReticle;
    public Transform dataGrabber;
    public GameObject dataObejct;
    public GameObject qrObject;
    
    public bool isOpen = true;


    public void OpenClose()
    {
        isOpen = !isOpen;
        if (isOpen)
        {
            dataGrabber.position = new Vector3(0, 0, 0);
            dataGrabber.rotation = Quaternion.Euler(0, 0, 0);
            dataObejct.transform.position = new Vector3(0, 0, 0);
            dataObejct.transform.rotation = Quaternion.Euler(0, 0, 0);
        }

        qrObject.SetActive(isOpen);
        QRAimReticle.SetActive(isOpen);
    }



}
