using UnityEngine;
using System;

public class StoveCounterSound : MonoBehaviour
{
    [SerializeField] private StowCounter stowCounter;
    AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        stowCounter.OnStateChanged += StowCounter_OnStateChanged;
    }

    private void StowCounter_OnStateChanged(object sender, StowCounter.OnStateChangedEventArgs e)
    {
        bool playSound = e.state == StowCounter.State.Frying || e.state == StowCounter.State.Fried;
        if (playSound)
        {
            audioSource.Play();
        }
        else
        {
            audioSource.Pause();
        }
    }
}