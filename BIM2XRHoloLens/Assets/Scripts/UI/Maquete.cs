using System.Collections;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;

public class Maquete : MonoBehaviour
{
    public float maqueteScale = 0.01f;
    public Material maqueteMaterial;
    private GameObject maqueteGameOBject;

    public void CreateMaquete(GameObject favLayer)
    {
        maqueteGameOBject = Instantiate(favLayer, Vector3.zero, Quaternion.identity);
        maqueteGameOBject.transform.SetParent(transform);
        maqueteGameOBject.transform.localPosition = Vector3.zero;
        maqueteGameOBject.transform.localRotation = Quaternion.identity;
        maqueteGameOBject.transform.localScale = new Vector3(maqueteScale, maqueteScale, maqueteScale);
        maqueteGameOBject.SetActive(true);
        ChangeMaqueteMaterial();
    }

    public void ChangeMaqueteMaterial()
    {
        foreach (Transform child in maqueteGameOBject.transform)
        {
            Renderer meshRenderer = child.GetComponent<Renderer>();
            if (meshRenderer != null)
            {
                meshRenderer.material = maqueteMaterial;
            }
        }
    }
}
