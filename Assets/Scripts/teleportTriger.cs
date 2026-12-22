using UnityEngine;

[RequireComponent(typeof(Collider))]
public class TeleportTrigger : MonoBehaviour
{
    [Header("Налаштування телепортації")]
    [Tooltip("Об'єкт (наприклад, порожній GameObject), у позицію якого відбудеться телепорт")]
    [SerializeField] private Transform targetPoint;

    [Tooltip("Додаткове зміщення відносно цільової точки")]
    [SerializeField] private Vector3 positionOffset = Vector3.zero;

    [Tooltip("Чи змінювати поворот об'єкта на поворот цільової точки")]
    [SerializeField] private bool matchRotation = false;

    [Tooltip("Тег об'єкта, який може активувати телепорт (залиште порожнім для будь-якого)")]
    [SerializeField] private string requiredTag = "Player";

    private void Reset()
    {
        // Автоматично вмикаємо Is Trigger на колайдері при додаванні скрипта
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (targetPoint == null)
        {
            Debug.LogWarning($"[{name}] Не вказано Target Point для телепортації!", this);
            return;
        }

        if (!string.IsNullOrEmpty(requiredTag) && !other.CompareTag(requiredTag))
            return;

        TeleportObject(other.transform);
    }

    private void TeleportObject(Transform obj)
    {
        Vector3 destination = targetPoint.position + positionOffset;

        // Якщо об'єкт використовує CharacterController, його потрібно тимчасово вимкнути перед зміною position
        CharacterController characterController = obj.GetComponent<CharacterController>();
        if (characterController != null)
        {
            characterController.enabled = false;
            obj.position = destination;
            if (matchRotation) obj.rotation = targetPoint.rotation;
            characterController.enabled = true;
            return;
        }

        // Для звичайних об'єктів та Rigidbody
        Rigidbody rb = obj.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.position = destination;
            if (matchRotation) rb.rotation = targetPoint.rotation;
            rb.linearVelocity = Vector3.zero; // Скидаємо інерцію падіння/руху (у старих версіях Unity: rb.velocity)
            rb.angularVelocity = Vector3.zero;
        }
        else
        {
            obj.position = destination;
            if (matchRotation) obj.rotation = targetPoint.rotation;
        }
    }

    private void OnDrawGizmos()
    {
        // Візуалізуємо зв'язок між тригером і точкою призначення в редакторі
        if (targetPoint != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, targetPoint.position);
            Gizmos.DrawWireSphere(targetPoint.position + positionOffset, 0.35f);
        }
    }
}