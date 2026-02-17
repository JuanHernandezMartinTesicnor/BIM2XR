using System;
using System.Runtime.InteropServices;
using UnityEngine;

public class NativePluginSelfTest : MonoBehaviour
{
    [DllImport("libquestRegistrationPlugin")]
    private static extern IntPtr CreateRegistration([In] double[] d, int c, bool e);

    public GameObject greenSphere;
    public GameObject redSphere;

    void Start()
    {
        try
        {
            double[] ds = new double[] { 0.1, 0.2 };
            IntPtr h = CreateRegistration(ds, ds.Length, false);

            if (h != IntPtr.Zero)
            {
                // SUCCESS → plugin cargado
                greenSphere.SetActive(true);
                redSphere.SetActive(false);
            }
            else
            {
                // FAILURE → plugin no se pudo crear
                greenSphere.SetActive(false);
                redSphere.SetActive(true);
            }
        }
        catch (Exception ex)
        {
            // NATIVE LIB NO CARGA → DLL not found, símbolos faltan, etc.
            greenSphere.SetActive(false);
            redSphere.SetActive(true);
        }
    }
}
