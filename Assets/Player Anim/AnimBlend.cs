using UnityEngine;

public class AnimationPlayer : MonoBehaviour
{
    [Header("Components")]
    [SerializeField] private Animator animator;

    [Header("Settings")]
    [SerializeField] private string speedParameterName = "Speed";
    [SerializeField] private float dampTime = 0.1f; // Плавність переходу між анімаціями

    // Поле для зчитування/встановлення стану: 0 = Idle, 0.5 = Walk, 1.0 = Run
    private float currentAnimValue = 0f;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();
    }

    /// <summary>
    /// Встановлює значення анімації (0 = Idle, 0.5 = Walk, 1.0 = Run)
    /// </summary>
    /// <param name="val">Значення від 0 до 1</param>
    public void SetAnimationState(float val)
    {
        // Обмежуємо значення у діапазоні від 0 до 1
        currentAnimValue = Mathf.Clamp01(val);
    }

    private void Update()
    {
        // Передаємо значення в Animator з плавною інтерполяцією (SetDamp)
        animator.SetFloat(speedParameterName, currentAnimValue, dampTime, Time.deltaTime);
    }
}