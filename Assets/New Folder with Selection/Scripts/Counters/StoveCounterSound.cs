using UnityEngine;

public class StoveCounterSound : MonoBehaviour
{
    [SerializeField] private StowCounter stoveCounter;
    AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        stoveCounter.OnStateChanged += StoveCounter_OnStateChanged;
    }

    private void StoveCounter_OnStateChanged(object sender, StoweCounter.OnStateChangedEventArgs e)
    {
        bool playSound = e.state == StoweCounter.State.Frying || e.state == StoweCounter.State.Fried;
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