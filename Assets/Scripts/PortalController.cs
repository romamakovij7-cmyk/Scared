using System.Collections;
using UnityEngine;

public class PortalController : MonoBehaviour
{
    [Header("Портал та Emission")]
    [Tooltip("Круглий об'єкт (наприклад, Cylinder, Disc або Quad) із матеріалом, у якого увімкнено Emission")]
    public Renderer portalRenderer;
    public Color emissionColor = new Color(0.2f, 0.8f, 1f);
    [Min(0f)] public float activeEmissionIntensity = 3.5f;
    [Min(0.05f)] public float activationDuration = 1.0f;

    [Header("Particle System навколо порталу")]
    public ParticleSystem portalParticles;

    [Header("Магічний звук")]
    public AudioSource audioSource;
    public AudioClip magicActivateSound;

    [Header("Керування клавішею")]
    public bool allowKeyActivation = true;
    public KeyCode activationKey = KeyCode.E;
    public bool toggleOnSecondPress = false;

    private Material portalMaterial;
    private Coroutine transitionRoutine;
    private bool isActive = false;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        if (portalRenderer != null)
        {
            
            portalMaterial = portalRenderer.material;
            portalMaterial.EnableKeyword("_EMISSION");
            SetEmissionIntensity(0f);
        }

        if (portalParticles != null)
        {
            portalParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void Update()
    {
        if (!allowKeyActivation) return;

        if (Input.GetKeyDown(activationKey))
        {
            if (toggleOnSecondPress)
                TogglePortal();
            else
                ActivatePortal();
        }
    }

 
    public void ActivatePortal()
    {
        if (isActive && !toggleOnSecondPress) return;

        isActive = true;

        if (portalParticles != null)
        {
            portalParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            portalParticles.Play();
        }

        if (audioSource != null && magicActivateSound != null)
        {
            audioSource.PlayOneShot(magicActivateSound);
        }

        StartEmissionTransition(activeEmissionIntensity);
    }

    public void DeactivatePortal()
    {
        isActive = false;

        if (portalParticles != null)
        {
            portalParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        StartEmissionTransition(0f);
    }

    public void TogglePortal()
    {
        if (isActive)
            DeactivatePortal();
        else
            ActivatePortal();
    }

    private void StartEmissionTransition(float targetIntensity)
    {
        if (portalMaterial == null) return;

        if (transitionRoutine != null)
            StopCoroutine(transitionRoutine);

        transitionRoutine = StartCoroutine(AnimateEmission(targetIntensity));
    }

    private IEnumerator AnimateEmission(float targetIntensity)
    {
        Color currentColor = portalMaterial.GetColor(EmissionColorId);
        Color targetColor = emissionColor * targetIntensity;

        float elapsed = 0f;
        while (elapsed < activationDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / activationDuration));
            portalMaterial.SetColor(EmissionColorId, Color.Lerp(currentColor, targetColor, t));
            yield return null;
        }

        portalMaterial.SetColor(EmissionColorId, targetColor);
        transitionRoutine = null;
    }

    private void SetEmissionIntensity(float intensity)
    {
        if (portalMaterial == null) return;
        portalMaterial.SetColor(EmissionColorId, emissionColor * intensity);
    }

    private void OnDestroy()
    {
        if (portalMaterial != null)
        {
            Destroy(portalMaterial);
        }
    }
}