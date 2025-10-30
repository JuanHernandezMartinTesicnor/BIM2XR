using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SamplingButton : MonoBehaviour
{
    public ButtonElements buttElements;
    public RegAlgorithmStateManager regAlgorithmStateManager;
    public List<int> sampleSizes = new List<int>() { 10000, 8000, 6000, 4000, 2000 };

    private int currSampleSizeIndex = 0;

    public void ChangeSample()
    {
        int nextSampleSize = sampleSizes[currSampleSizeIndex];
        currSampleSizeIndex = (currSampleSizeIndex + 1) % sampleSizes.Count;
        regAlgorithmStateManager._registrationManager.SetDownsamplingSize(nextSampleSize);
        buttElements.buttonText.text = "SampleSize\n" + nextSampleSize;
    }

}
