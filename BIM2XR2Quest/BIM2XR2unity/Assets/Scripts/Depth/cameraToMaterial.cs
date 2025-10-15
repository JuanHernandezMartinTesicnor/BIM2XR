using System.Collections;
using System.Collections.Generic;
using PassthroughCameraSamples;
using UnityEngine;

public class cameraToMaterial : MonoBehaviour
{
    public WebCamTextureManager webcamManager;
    public Renderer rend;
    public string textureName;

    private Texture2D picture;

    // Update is called once per frame
    void Start()
    {
        InvokeRepeating(nameof(TakePicture), 2.0f, 0.5f);
    }

    public void TakePicture()
    {
        int width = webcamManager.WebCamTexture.width;
        int height = webcamManager.WebCamTexture.height;

        if (picture == null)
        {
            picture = new Texture2D(width, height);
        }

        Color32[] pixels = new Color32[width * height];
        webcamManager.WebCamTexture.GetPixels32(pixels);
        picture.SetPixels32(pixels);
        picture.Apply();

        rend.material.SetTexture(textureName, picture);
    }
}
