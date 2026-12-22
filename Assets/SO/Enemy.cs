using UnityEngine;

public class Enemy : MonoBehaviour
{
    [Header("Дані ворога")]
    public EnemyData data;

    private int currentHealth;
    private Renderer rend;

    void Start()
    {
        if (data == null)
        {
            Debug.LogError("EnemyData не підключений! Об'єкт: " + gameObject.name);
            return;
        }

        // Ініціалізація з SO
        currentHealth = data.health;
        gameObject.name = data.enemyName;

        // Застосовуємо колір
        rend = GetComponent<Renderer>();
        if (rend != null)
            rend.material.color = data.enemyColor;

        Debug.Log($"Створено: {data.enemyName} | HP: {currentHealth} | Speed: {data.speed} | Range: {data.attackRange}");
    }

    void Update()
    {
        if (data == null)
            return;

        // Рух уперед зі швидкістю з SO
        transform.Translate(Vector3.forward * data.speed * Time.deltaTime);
    }

    public bool IsInRange(Transform target)
    {
        if (target == null || data == null)
            return false;

        float distance = Vector3.Distance(transform.position, target.position);
        return distance <= data.attackRange;
    }

    public void TakeDamage(int amount)
    {
        currentHealth -= amount;
        Debug.Log($"{data.enemyName} отримав {amount} шкоди. HP: {currentHealth}");

        if (currentHealth <= 0)
            Die();
    }

    private void Die()
    {
        Debug.Log(data.enemyName + " знищений!");
        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        if (data == null)
            return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, data.attackRange);
    }
}