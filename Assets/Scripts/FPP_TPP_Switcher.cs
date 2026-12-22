using UnityEngine;

public class MinecraftCameraStyle : MonoBehaviour
{
    [Header("References")]
    public Transform mainCamera;     // Main Camera
    public Transform playerBody;     // Сам персонаж (скрипт FirstPersonController)
    public Transform headBone;       // Кістка Head з Mixamo

    [Header("Offsets (Позиція очей)")]
    public Vector3 fppPosition = new Vector3(0f, 1.6f, 0.15f);

    [Header("Settings")]
    public float mouseSensitivity = 2f;
    public float maxUpAngle = 60f;
    public float maxDownAngle = 60f;

    [Header("Head Deadzone Settings")]
    [Range(10f, 85f)]
    public float maxHeadTurn = 45f;      // На скільки градусів спершу повертається голова
    public float headReturnSpeed = 6f;

    private float verticalRotation = 0f;
    private float headYawOffset = 0f;    // Поточний поворот голови відносно тіла
    private Animator animator;

    void Start()
    {
        animator = GetComponentInChildren<Animator>();
        if (animator == null) animator = GetComponent<Animator>();

        if (playerBody == null) playerBody = transform.root; // Якщо не вказано, беремо головний об'єкт

        SetupCameraMask();
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        // 1. Вертикальний огляд (вгору-вниз)
        verticalRotation -= mouseY;
        verticalRotation = Mathf.Clamp(verticalRotation, -maxDownAngle, maxUpAngle);

        // 2. Горизонтальний огляд: спочатку крутиться голова, а тіло стоїть
        if (Mathf.Abs(mouseX) > 0.001f)
        {
            headYawOffset += mouseX;

            // Якщо голова досягла ліміту (45 градусів) — тягнемо за собою тіло персонажа
            if (headYawOffset > maxHeadTurn)
            {
                float excess = headYawOffset - maxHeadTurn;
                headYawOffset = maxHeadTurn;
                if (playerBody != null)
                {
                    playerBody.Rotate(Vector3.up * excess);
                }
            }
            else if (headYawOffset < -maxHeadTurn)
            {
                float excess = headYawOffset + maxHeadTurn;
                headYawOffset = -maxHeadTurn;
                if (playerBody != null)
                {
                    playerBody.Rotate(Vector3.up * excess);
                }
            }
        }
        else
        {
            // Коли зупинилися — голова плавно повертається прямо відносно тіла
            headYawOffset = Mathf.Lerp(headYawOffset, 0f, Time.deltaTime * headReturnSpeed);
        }
    }

    void LateUpdate()
    {
        // Позиція камери
        if (mainCamera != null)
        {
            mainCamera.localPosition = fppPosition;
            mainCamera.localEulerAngles = new Vector3(verticalRotation, 0f, 0f);
        }

        // Поворот кістки голови
        if (headBone != null)
        {
            Vector3 rot = headBone.localEulerAngles;
            headBone.localEulerAngles = new Vector3(
                rot.x + verticalRotation,
                rot.y + headYawOffset,
                rot.z
            );
        }
    }

    void SetupCameraMask()
    {
        if (mainCamera == null) return;
        Camera camComponent = mainCamera.GetComponent<Camera>();
        if (camComponent == null) return;

        int playerBodyLayer = LayerMask.NameToLayer("PlayerBody");
        if (playerBodyLayer != -1)
        {
            camComponent.cullingMask &= ~(1 << playerBodyLayer);
        }
    }
}