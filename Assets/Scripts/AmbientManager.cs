using System.Collections;
using UnityEngine;

public class AmbientManager : MonoBehaviour
{
    [Header("Audio Sources")]
    public AudioSource forestAmbient;
    public AudioSource caveAmbient;

    [Header("Settings")]
    [Min(0.01f)]
    public float crossfadeDuration = 2.0f;

    [Range(0f, 1f)]
    public float forestTargetVolume = 0.5f;

    [Range(0f, 1f)]
    public float caveTargetVolume = 0.5f;

    private Coroutine activeTransition;

    private void Start()
    {
        if (forestAmbient != null && forestAmbient.playOnAwake)
        {
            forestAmbient.volume = forestTargetVolume;
        }
    }

    public void TransitionToCave()
    {
        StartCrossfade(forestAmbient, caveAmbient, caveTargetVolume);
    }

    public void TransitionToForest()
    {
        StartCrossfade(caveAmbient, forestAmbient, forestTargetVolume);
    }

    private void StartCrossfade(AudioSource fadeOut, AudioSource fadeIn, float targetInVolume)
    {
        if (activeTransition != null)
        {
            StopCoroutine(activeTransition);
        }

        activeTransition = StartCoroutine(CrossfadeRoutine(fadeOut, fadeIn, targetInVolume));
    }

    private IEnumerator CrossfadeRoutine(AudioSource fadeOut, AudioSource fadeIn, float targetInVolume)
    {
        float startOutVolume = fadeOut != null ? fadeOut.volume : 0f;
        float startInVolume = fadeIn != null ? fadeIn.volume : 0f;

        if (fadeIn != null && !fadeIn.isPlaying)
        {
            fadeIn.volume = 0f;
            startInVolume = 0f;
            fadeIn.Play();
        }

        float elapsed = 0f;

        while (elapsed < crossfadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / crossfadeDuration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            if (fadeOut != null)
            {
                fadeOut.volume = Mathf.Lerp(startOutVolume, 0f, smoothT);
            }

            if (fadeIn != null)
            {
                fadeIn.volume = Mathf.Lerp(startInVolume, targetInVolume, smoothT);
            }

            yield return null;
        }

        if (fadeOut != null)
        {
            fadeOut.volume = 0f;
            fadeOut.Stop();
        }

        if (fadeIn != null)
        {
            fadeIn.volume = targetInVolume;
        }

        activeTransition = null;
    }
}