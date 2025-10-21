using System.Collections;
using System.Collections.Generic;
using Microsoft.MixedReality.Toolkit.UI;
using UnityEngine;

public class SamplingButton : MonoBehaviour
{
    public ButtonConfigHelper buttonConfigHelper;
    public RegAlgorithmStateManager regAlgorithmStateManager;
    public List<double> sampleSizes = new List<double>() { 0.1, 0.15, 0.2, 0.3 };

    private int currSampleSizeIndex = 0;

    public void ChangeSample()
    {
        double nextSampleSize = sampleSizes[currSampleSizeIndex];
        currSampleSizeIndex = (currSampleSizeIndex + 1) % sampleSizes.Count;
        regAlgorithmStateManager._registrationManager.SetDownsamplingSize(nextSampleSize);
        buttonConfigHelper.MainLabelText = "SampleSize\n" + nextSampleSize;
    }

}
