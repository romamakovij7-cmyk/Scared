
using UnityEngine;

public class UnderwaterCameraSwitcher : MonoBehaviour
{
    [Header("Water")]
    public Transform waterSurface;

    [Header("Underwater Effects")]
    public GameObject underwaterVolume;
    public GameObject underwaterRays;

    [Header("Settings")]
    public float transitionOffset = 0.05f;

    private bool isUnderwater;

    void Start()
    {
        SetUnderwater(false);
    }

    void Update()
    {
        if (waterSurface == null) return;

        float cameraY = transform.position.y;
        float waterY = waterSurface.position.y;

        bool shouldBeUnderwater = isUnderwater
            ? cameraY < waterY + transitionOffset
            : cameraY < waterY - transitionOffset;

        if (shouldBeUnderwater != isUnderwater)
        {
            SetUnderwater(shouldBeUnderwater);
        }
    }

    void SetUnderwater(bool state)
    {
        isUnderwater = state;

        if (underwaterVolume != null)
            underwaterVolume.SetActive(state);

        if (underwaterRays != null)
            underwaterRays.SetActive(state);
    }
}
