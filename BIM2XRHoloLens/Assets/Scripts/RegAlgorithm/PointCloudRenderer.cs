using UnityEngine;
using System.Collections.Generic;

public class PointCloudRenderer : MonoBehaviour
{
    public GameObject chunckElem;
    List<GameObject> chuncks = new List<GameObject>();

    public void AddPoints(ref Vector3[] arrVertices, Color pointColor)
    {
        GameObject chunck = Instantiate(chunckElem, new Vector3(0.0f, 0.0f, 0.0f), Quaternion.identity, this.gameObject.transform);
        chunck.transform.parent = transform;
        chunck.transform.localPosition = Vector3.zero;
        chunck.transform.localRotation = Quaternion.identity;
        chunck.transform.localScale = Vector3.one;
        chuncks.Add(chunck);

        chunck.GetComponent<PCDElemRenderer>().AddPoints(ref arrVertices, pointColor);
    }

    public void Clear()
    {
        int count = chuncks.Count;
        for (int i = 0; i < count; i++)
        {
            Destroy(chuncks[i]);
        }
        chuncks = new List<GameObject>();
    }
}
