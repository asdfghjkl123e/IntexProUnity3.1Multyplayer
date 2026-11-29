using UnityEngine;

[CreateAssetMenu(fileName = "Sfx SO")]
public class SFXSO : ScriptableObject
{
    public AudioClip[] chop;
    public AudioClip[] delivery;
    public AudioClip[] deliveryFailed;
    public AudioClip[] deliverySuccess;
    public AudioClip[] footsteps;
    public AudioClip[] objectDrop;
    public AudioClip sizzle;
    public AudioClip[] objectPickup;
    public AudioClip[] trash;
    public AudioClip[] warning;
}
