using UnityEngine;

public class RaycastNormalVisualizer : MonoBehaviour
{
    [Header("Налаштування променя")]
    [SerializeField] private Camera targetCamera;
    [SerializeField] private float maxDistance = 100f;
    [SerializeField] private LayerMask hitMask = ~0;

    [Header("Візуалізація нормалі")]
    [SerializeField] private float normalLength = 2f;
    [SerializeField] private bool logOnSurfaceChange = true;

    private Collider _lastHitCollider;

    private void Awake()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }
    }

    private void Update()
    {
        if (targetCamera == null) return;

        Ray ray = targetCamera.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, hitMask))
        {
            // Зелена лінія: від початку променя до точки зіткнення
            Debug.DrawLine(ray.origin, hit.point, Color.green);

            // Синій промінь: нормаль поверхні в точці зіткнення
            Debug.DrawRay(hit.point, hit.normal * normalLength, Color.blue);

            if (logOnSurfaceChange && hit.collider != _lastHitCollider)
            {
                _lastHitCollider = hit.collider;
                Debug.Log($"Об'єкт: {hit.collider.name} | hit.point: {hit.point} | hit.normal: {hit.normal}");
            }
        }
        else
        {
            _lastHitCollider = null;
        }
    }
}