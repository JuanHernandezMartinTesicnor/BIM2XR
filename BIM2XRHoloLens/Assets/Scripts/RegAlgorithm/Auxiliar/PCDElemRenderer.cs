using UnityEngine;
using System.Collections.Generic;

public class PCDElemRenderer : MonoBehaviour
{
    public GameObject pointCloudElem;
    List<GameObject> points = new List<GameObject>();

    public void AddPoints(ref Vector3[] arrVertices)
    {
        for (int i = 0; i < arrVertices.Length; i++)
        {
            GameObject elem = GameObject.Instantiate(pointCloudElem);
            elem.transform.parent = transform;
            elem.transform.localPosition = arrVertices[i];
            elem.transform.localRotation = Quaternion.identity;
            points.Add(elem);
        }

        StaticBatchingUtility.Combine(this.gameObject);
    }
}
