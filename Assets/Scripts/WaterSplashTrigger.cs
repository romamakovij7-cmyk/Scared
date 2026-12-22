
using UnityEngine;

public class WaterSplashTrigger : MonoBehaviour
{
    [Header("Player")]
    public Transform player;
    public Collider playerCollider;

    [Header("Water")]
    public Transform waterSurface;
    public BoxCollider waterArea;

    [Header("Splash")]
    public ParticleSystem splashPrefab;
    public float minimumFallSpeed = 2f;
    public float maximumFallSpeed = 12f;

    private float previousY;
    private bool initialized;

    void Start()
    {
        if (player == null) return;

        previousY = GetPlayerBottom();
        initialized = true;
    }

    float GetPlayerBottom()
    {
        if (playerCollider != null)
            return playerCollider.bounds.min.y;

        return player.position.y;
    }

    void Update()
    {
        if (player == null || waterSurface == null ||
            waterArea == null || splashPrefab == null)
            return;

        float currentY = GetPlayerBottom();

        if (!initialized)
        {
            previousY = currentY;
            initialized = true;
            return;
        }

        float speed = (previousY - currentY) /
                      Mathf.Max(Time.deltaTime, 0.0001f);

        float waterY = waterSurface.position.y;

        bool crossedWater =
            previousY > waterY && currentY <= waterY;

        Vector3 checkPosition = new Vector3(
            player.position.x,
            waterY - 0.05f,
            player.position.z
        );

        bool insidePool = waterArea.bounds.Contains(checkPosition);

        if (crossedWater && insidePool &&
            speed >= minimumFallSpeed)
        {
            CreateSplash(speed);
        }

        previousY = currentY;
    }

    void CreateSplash(float speed)
    {
        float size = Mathf.Lerp(
            0.7f,
            2.5f,
            Mathf.InverseLerp(
                minimumFallSpeed,
                maximumFallSpeed,
                speed
            )
        );

        Vector3 position = new Vector3(
            player.position.x,
            waterSurface.position.y,
            player.position.z
        );

        ParticleSystem splash = Instantiate(
            splashPrefab,
            position,
            Quaternion.identity
        );

        splash.transform.localScale = Vector3.one * size;
        splash.Play();

        Destroy(splash.gameObject, 4f);
    }
}
