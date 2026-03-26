using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlaySounds : MonoBehaviour
{
    private AudioSource audioSource;
    public AudioClip buttonPressSound;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
    }

    public void PlayButtonPressSound()
    {
        if (audioSource != null && buttonPressSound != null)
        {
            Debug.Log("Playing button press sound");
            audioSource.PlayOneShot(buttonPressSound);
        }
    }
}
