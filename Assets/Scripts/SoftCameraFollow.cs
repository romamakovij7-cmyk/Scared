using UnityEngine;

public class FPSCameraRig : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Перетягни сюди свою Main Camera")]
    public Transform playerCamera;
    [Tooltip("Перетягни сюди кістку Head із твого скелета Mixamo")]
    public Transform headBone;

    [Header("Mouse Look Settings")]
    public float mouseSensitivity = 2.0f;
    public float maxVerticalAngle = 80f;
    public float minVerticalAngle = -80f;

    [Header("Head Tilt / Sway (Зовсім трішки ротації від анімації)")]
    [Tooltip("Швидкість, з якою камера ледь-ледь підлаштовується під поворот голови")]
    public float headSwayWeight = 0.15f; // Чим менше, тим менше камера реагує на мікро-рухи голови

    private float verticalRotation = 0f;
    private float horizontalRotation = 0f;

    void Start()
    {
        // Блокуємо курсор по центру екрана
        Cursor.lockState = CursorLockMode.Locked;

        if (playerCamera == null && Camera.main != null)
        {
            playerCamera = Camera.main.transform;
        }

        horizontalRotation = transform.eulerAngles.y;
    }

    void Update()
    {
        // 1. Поворот від мишки (огляд гравця)
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        horizontalRotation += mouseX;
        verticalRotation -= mouseY;
        verticalRotation = Mathf.Clamp(verticalRotation, minVerticalAngle, maxVerticalAngle);

        // Повертаємо тіло гравця по горизонталі
        transform.rotation = Quaternion.Euler(0f, horizontalRotation, 0f);

        // 2. Ставимо камеру на рівень голови
        if (headBone != null && playerCamera != null)
        {
            // Базова позиція камери на рівні кістки голови (з невеликим зміщенням вперед, щоб не зазирати всередину)
            Vector3 targetPosition = headBone.position + headBone.forward * 0.1f + Vector3.up * 0.05f;
            playerCamera.position = targetPosition;

            // 3. Ротація камери: керується мишкою по вертикалі, АЛЕ додаємо крихту (headSwayWeight) від ротації голови, щоб було "живо"
            Quaternion mouseRotation = Quaternion.Euler(verticalRotation, horizontalRotation, 0f);

            if (headSwayWeight > 0f)
            {
                // Змішуємо огляд мишки і ледь-ледь поворот кістки голови
                Quaternion blendedRotation = Quaternion.Slerp(mouseRotation, headBone.rotation, headSwayWeight);
                playerCamera.rotation = blendedRotation;
            }
            else
            {
                playerCamera.rotation = mouseRotation;
            }
        }
    }
}