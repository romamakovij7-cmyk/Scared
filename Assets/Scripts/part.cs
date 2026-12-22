using UnityEngine;

public class SparkEffectController : MonoBehaviour
{
    public ParticleSystem sparkEffect;
    public AudioSource audioSource;
    public AudioClip sparkSound;

    public void PlaySpark()
    {
        sparkEffect.Play();
        audioSource.PlayOneShot(sparkSound);
    }
    public void Update()
    {
        if (Input.GetKey(KeyCode.H))
            PlaySpark();
    }
}