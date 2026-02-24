using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Maquete : MonoBehaviour
{
    public float maqueteScale = 0.01f;
    public Transform maqueteCenter;
    public Material maqueteMaterial;
    public Material roomCenterMaterial;
    private GameObject maqueteGameOBject;
    private List<GameObject> roomCenters;

    public void CreateMaquete(GameObject model, List<GameObject> inRoomCenters)
    {

        
        model.SetActive(false);
        maqueteGameOBject = Instantiate(model, model.transform.position, Quaternion.identity);
        model.SetActive(true);

        // Desactivar scripts de lógica en la maqueta
        foreach (var script in maqueteGameOBject.GetComponentsInChildren<MonoBehaviour>())
        {
            script.enabled = false;
        }
        maqueteGameOBject.SetActive(true);

        CreateRoomCenters(inRoomCenters, maqueteGameOBject.transform);
        maqueteGameOBject.transform.position = new Vector3(0, 0, 0);
        maqueteGameOBject.transform.SetParent(transform);
        MoveMqueteToCenter();
        
        maqueteGameOBject.SetActive(true);
        ChangeMaqueteMaterial();

        maqueteGameOBject.SetActive(true);
    }

    public void DeleteMaquete()
    {
        if (maqueteGameOBject != null)
        {
            Destroy(maqueteGameOBject);
        }

        if (roomCenters != null)
        {
            foreach (GameObject roomCenter in roomCenters)
            {
                Destroy(roomCenter);
            }
            roomCenters.Clear();
        }
    }


    public void ChangeMaqueteMaterial()
    {
        SetMaqueteActive(maqueteGameOBject, true);
        Renderer[] renderers = maqueteGameOBject.GetComponentsInChildren<Renderer>();
        print("Renderers count: " + renderers.Length);
        foreach (Renderer renderer in renderers)
        {
            if (renderer.gameObject.name.Contains("RoomCenter"))
            {
                renderer.gameObject.SetActive(false);
                continue;
            }

            renderer.gameObject.SetActive(true);
            if (renderer.material != null)
            {
                renderer.material = maqueteMaterial;
            }
        }

        foreach (GameObject roomCenter in roomCenters)
        {
            Renderer meshRenderer = roomCenter.GetComponent<Renderer>();
            if (meshRenderer != null)
            {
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

    private void SetMaqueteActive(GameObject obj, bool state)
    {
        obj.SetActive(state);
        foreach (Transform child in obj.transform)
        {
            SetMaqueteActive(child.gameObject, state);
        }
    }


    private void MoveMqueteToCenter()
    {
        maqueteGameOBject.transform.localPosition = Vector3.zero;
        maqueteGameOBject.transform.localRotation = Quaternion.identity;

        AutoScaleMaquete();

        //calculate the offset of each room center from the maquete center
        Vector3 medianOffset = Vector3.zero;
        foreach (GameObject roomCenter in roomCenters)
        {
            Vector3 offset = roomCenter.transform.position - maqueteGameOBject.transform.position;
            medianOffset += offset;
        }
        medianOffset /= roomCenters.Count;

        //move the maquete to the center of the room centers
        Vector3 maquetePosition = maqueteGameOBject.transform.position - medianOffset;
        maqueteGameOBject.transform.position = maquetePosition;
    }

    private void AutoScaleMaquete()
    {
        Bounds bounds = new Bounds(maqueteCenter.transform.position, Vector3.zero);
        Renderer[] renderers = maqueteGameOBject.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0) return;

        foreach (Renderer renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
        }

        float maxSize = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        float targetSize = maqueteScale; // tamaño deseado en metros en la UI (ajusta según tu caso)

        float scaleFactor = targetSize / maxSize;

        maqueteGameOBject.transform.localScale = Vector3.one * scaleFactor;
    }
}
