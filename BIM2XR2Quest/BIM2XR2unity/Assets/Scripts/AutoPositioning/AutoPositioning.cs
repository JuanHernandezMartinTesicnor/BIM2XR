using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class AutoPositioning : MonoBehaviour
{
    public RegistrationManager regManager;
    public DataReceiver dataReceiver;

    public Transform datatransform;
    public Transform dataParentTransform;
    public GameObject debugSphere;

    public void AutoPositionSttart()
    {
        StartCoroutine(RunRegistrationCoroutine());
    }

    public IEnumerator  RunRegistrationCoroutine()
    {
        yield return null;
        Matrix4x4 transformMatrix = regManager.Registration();
        dataReceiver.currentRoom = regManager.roomSelected;
        ApplyTransform(transformMatrix);
        regManager.CleanTarget();
        dataReceiver.ShowAllModels();
    }

    public void ApplyTransform(Matrix4x4 transformMatrix)
    {
        dataParentTransform.position = Vector3.zero;
        dataParentTransform.rotation = Quaternion.identity;
        Vector3 initPos = datatransform.transform.position;
        Quaternion initRot = datatransform.transform.rotation;
        datatransform.transform.position = transformMatrix.MultiplyPoint(initPos);
        datatransform.transform.rotation = transformMatrix.rotation * initRot;
    }

}
