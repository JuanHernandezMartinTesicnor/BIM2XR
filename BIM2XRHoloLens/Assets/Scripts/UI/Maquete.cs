using System.Collections;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using Vuforia;

public class Maquete : MonoBehaviour
{
    public float maqueteScale = 0.01f;
    public Material maqueteMaterial;
    public Material roomCenterMaterial;
    private GameObject maqueteGameOBject;
    private List<GameObject> roomCenters;

    public void CreateMaquete(GameObject model, List<GameObject> inRoomCenters)
    {
        maqueteGameOBject = Instantiate(model, model.transform.position, Quaternion.identity);
        CreateRoomCenters(inRoomCenters, maqueteGameOBject.transform);
        maqueteGameOBject.transform.position = new Vector3(0, 0, 0);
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
            if (child.name == "RoomCenters")
            {
                continue;
            }

            child.gameObject.SetActive(true);
            foreach (Transform grandChild in child)
            {
                Renderer meshRenderer = grandChild.GetComponent<Renderer>();
                if (meshRenderer != null)
                {
                    meshRenderer.material = maqueteMaterial;
                }
            }
        }

        foreach (GameObject roomCenter in roomCenters)
        {
            Renderer meshRenderer = roomCenter.GetComponent<Renderer>();
            if (meshRenderer != null)
            {
                print(roomCenter.name);
                meshRenderer.material = roomCenterMaterial;
            }
        }
    }

    public void CreateRoomCenters(List<GameObject> inRoomCenters, Transform favLayerTransform)
    {
        roomCenters = new List<GameObject>();
        foreach (GameObject roomCenter in inRoomCenters)
        {
            GameObject newRoomCenter = Instantiate(roomCenter, roomCenter.transform.position, Quaternion.identity);
            newRoomCenter.transform.SetParent(favLayerTransform);
            roomCenters.Add(newRoomCenter);
        }
    }


    public void ChooseRoomCenter(int inRoomCenterIndex)
    {
        for (int roomCenterIndex = 0; roomCenterIndex < roomCenters.Count; roomCenterIndex++)
        {
            if (roomCenterIndex == inRoomCenterIndex)
            {
                roomCenters[roomCenterIndex].SetActive(true);
            }
            else
            {
                roomCenters[roomCenterIndex].SetActive(false);
            }
        }
    }
}
