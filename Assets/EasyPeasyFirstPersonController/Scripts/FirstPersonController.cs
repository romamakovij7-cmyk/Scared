namespace EasyPeasyFirstPersonController
{
    using UnityEngine;

    public partial class FirstPersonController : MonoBehaviour
    {
        [Header("Settings")]
        public float walkSpeed = 3f;
        public float sprintSpeed = 5f;
        public float crouchSpeed = 1.5f;
        public float jumpSpeed = 4f;
        public float gravity = 9.81f;
        public float slideDuration = 0.7f;
        public float slideSpeed = 6f;
        public float mouseSensitivity = 2f;
        public float strafeTiltAmount = 2f;

        [Header("Head Animation Bone")]
        public Transform headBone;            // Кістка Head з Mixamo
        [Range(10f, 85f)]
        public float maxHeadTurn = 45f;          // Максимальний поворот голови в боки
        public float headTurnSensitivity = 1.5f; // Чутливість повороту голови
        private float headYawOffset = 0f;       // Поточний кут повороту голови

        [Header("Lean Settings (Піки зза стінки як в PUBG)")]
        public KeyCode leanLeftKey = KeyCode.Q;
        public KeyCode leanRightKey = KeyCode.E;
        public float leanAngle = 15f;           // Кут нахилу камери
        public float leanDistance = 0.4f;       // Зсув камери вбік
        public float leanSpeed = 12f;           // Швидкість переходу в нахил

        private float currentLeanAngle = 0f;
        private float currentLeanOffset = 0f;
        private float targetLeanAngle = 0f;
        private float targetLeanOffset = 0f;
        private float originalCamX = 0f;

        [Header("Movement Polish")]
        public float groundAcceleration = 50f;
        public float groundDeceleration = 60f;
        [HideInInspector] public Vector3 currentVelocity;

        [Header("Advanced Mechanics")]
        public bool enableSmoothCrouch = true;
        public float crouchTransitionSpeed = 10f;
        public bool enableSlopeSliding = true;
        public float slideUphillFriction = 3f;
        public float slideSteerControl = 4f;

        [Header("References")]
        public Transform playerCamera;
        public Transform cameraParent;
        public Transform groundCheck;
        public LayerMask groundMask;

        [HideInInspector] public CharacterController characterController;
        [HideInInspector] public IInputManager input;
        [HideInInspector] public Vector3 moveDirection;
        [HideInInspector] public bool isGrounded;

        private PlayerBaseState currentState;
        private PlayerStateFactory states;
        private float xRotation = 0f;
        private float currentTilt;
        private float tiltVelocity;

        public PlayerBaseState CurrentState { get => currentState; set => currentState = value; }

        [Header("Visual Settings")]
        public float normalFov = 60f;
        public float sprintFov = 75f;
        public float slideFovBoost = 5f;
        public float fovChangeSpeed = 8f;
        public float bobAmount = 0.03f;
        public float bobSpeed = 12f;
        public float recoilReturnSpeed = 5f;

        [HideInInspector] public Camera cam;
        [HideInInspector] public float targetFov;
        [HideInInspector] public float currentBobIntensity;
        [HideInInspector] public float currentBobSpeed;
        [HideInInspector] public float targetTilt;

        private float bobTimer;
        private float fovVelocity;
        private float originalCamY;

        [HideInInspector] public float cameraShakeTimer;
        [HideInInspector] public float cameraShakeIntensity;

        [Header("Height Settings")]
        public float standingCameraHeight = 1.75f;
        public float crouchingCameraHeight = 1f;
        public float crouchingCharacterControllerHeight = 1f;
        [HideInInspector] public float standingCharacterControllerHeight = 1.8f;
        [HideInInspector] public Vector3 standingCharacterControllerCenter = new Vector3(0, 0.9f, 0);
        [HideInInspector] public float targetCameraY;

        [Header("Ledge Settings")]
        public LayerMask ledgeLayer;
        public float ledgeDetectionDistance = 1f;
        public float climbDuration = 0.6f;
        public float climbHeightArc = 0.4f;
        public float climbTiltAmount = -7f;

        [Header("Swimming Settings")]
        public float swimSpeed = 4f;
        public float swimSprintSpeed = 6f;
        public float waterDrag = 2f;
        public LayerMask waterMask;
        [HideInInspector] public bool isInWater;
        [HideInInspector] public float currentLedgeCooldown;

        [Header("Visual Preferences")]
        public bool useFovKick = true;
        public bool useHeadBob = true;
        public bool useCameraTilt = true;
        public bool useClimbTilt = true;

        [Header("Animation Settings")]
        public Animator animator;
        [SerializeField] private string animSpeedParam = "Speed";
        [SerializeField] private string animStrafeParam = "Strafe";
        [SerializeField] private string animJumpTrigger = "Jump";
        [SerializeField] private string animGroundedBool = "IsGrounded";
        [SerializeField] private float animDampTime = 0.1f;

        [Header("Debug")]
        public bool currentStateDebug = true;

        void OnGUI()
        {
            if (currentState != null && Application.isEditor && currentStateDebug)
                GUILayout.Label("Current State: " + currentState.GetType().Name);
        }

        private void Awake()
        {
            cam = playerCamera.GetComponent<Camera>();
            targetFov = normalFov;
            targetCameraY = standingCameraHeight;
            originalCamY = standingCameraHeight;

            if (cameraParent != null)
                originalCamX = cameraParent.localPosition.x;

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            characterController = GetComponent<CharacterController>();
            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            standingCharacterControllerHeight = characterController.height;
            standingCharacterControllerCenter = characterController.center;
            input = GetComponent<IInputManager>();
            states = new PlayerStateFactory(this);

            currentState = states.Grounded();
            currentState.EnterState();
        }

        private void Update()
        {
            if (currentLedgeCooldown > 0)
                currentLedgeCooldown -= Time.deltaTime;

            HandleLean(); // Обробка піків з-за стінки

            isGrounded = characterController.isGrounded || Physics.CheckSphere(groundCheck.position, characterController.radius * 0.9f, groundMask, QueryTriggerInteraction.Ignore);

            currentState.UpdateState();
            HandleRotation();
            UpdateVisuals();
            UpdateAnimations();
        }

        private void LateUpdate()
        {
            if (headBone != null)
            {
                Vector3 rot = headBone.localEulerAngles;
                // X — кивок вгору/вниз, Y — поворот голови в боки з обмеженням
                headBone.localEulerAngles = new Vector3(
                    rot.x + xRotation,
                    rot.y + headYawOffset,
                    rot.z
                );
            }
        }

        // --- ЛОГІКА НАХИЛІВ (ПІКІВ) ЗЗА СТІНКИ ---
        private void HandleLean()
        {
            targetLeanAngle = 0f;
            targetLeanOffset = 0f;

            if (Input.GetKey(leanLeftKey) && !Input.GetKey(leanRightKey))
            {
                targetLeanAngle = leanAngle;
                targetLeanOffset = -leanDistance;
            }
            else if (Input.GetKey(leanRightKey) && !Input.GetKey(leanLeftKey))
            {
                targetLeanAngle = -leanAngle;
                targetLeanOffset = leanDistance;
            }

            currentLeanAngle = Mathf.Lerp(currentLeanAngle, targetLeanAngle, Time.deltaTime * leanSpeed);
            currentLeanOffset = Mathf.Lerp(currentLeanOffset, targetLeanOffset, Time.deltaTime * leanSpeed);
        }

        private static float currentAnimSpeedZ = 0f;
        private static float currentAnimStrafeX = 0f;

        private void UpdateAnimations()
        {
            if (animator == null) return;

            animator.SetBool(animGroundedBool, isGrounded);

            if (!isGrounded)
            {
                animator.SetFloat(animSpeedParam, 0f);
                animator.SetFloat(animStrafeParam, 0f);
                return;
            }

            // Напряму перевіряємо затискання Ctrl або стан присідання (без очікування камери!)
            bool isCrouchingNow = Input.GetKey(KeyCode.LeftControl)
                                 || (currentState != null && currentState.GetType().Name.ToLower().Contains("crouch"))
                                 || targetCameraY < standingCameraHeight - 0.05f;

            float rawMoveX = input != null ? input.moveInput.x : 0f;
            float rawMoveZ = input != null ? input.moveInput.y : 0f;

            if (isCrouchingNow)
            {
                // Забороняємо стрейфи у присіді
                currentAnimStrafeX = 0f;
                animator.SetFloat(animStrafeParam, 0f);

                bool isMoving = (Mathf.Abs(rawMoveX) > 0.1f || Mathf.Abs(rawMoveZ) > 0.1f);

                // Визначаємо цільову координату
                float targetCrouchZ = isMoving ? -1.5f : -2.0f; // -1.5f = Walk, -2.0f = Idle

                // Якщо параметр зараз знаходиться в "зоні ходьби" (вище -1.25), МИТТЄВО скидаємо його у присід,
                // щоб аніматор НЕ проходячи через -1 (Walking Backward) одразу опинився в присіді!
                if (currentAnimSpeedZ > -1.25f)
                {
                    currentAnimSpeedZ = targetCrouchZ;
                }
                else
                {
                    // Якщо ми вже в зоні присідання, плавно перемикаємо між Idle (-2) та Walk (-1.5)
                    currentAnimSpeedZ = Mathf.MoveTowards(currentAnimSpeedZ, targetCrouchZ, 8.0f * Time.deltaTime);
                }

                animator.SetFloat(animSpeedParam, currentAnimSpeedZ);
            }
            else
            {
                // Якщо встали — якщо ми були у присіді (менше -1.25), миттєво повертаємося в зону Idle (0)
                if (currentAnimSpeedZ < -1.25f)
                {
                    currentAnimSpeedZ = 0f;
                }

                Vector3 horizontalVelocity = new Vector3(characterController.velocity.x, 0, characterController.velocity.z);
                bool isRunning = horizontalVelocity.magnitude > walkSpeed + 0.5f;
                float animSpeedMultiplier = isRunning ? 2f : 1f;

                float targetZ = rawMoveZ * animSpeedMultiplier;
                float targetX = rawMoveX * animSpeedMultiplier;

                currentAnimSpeedZ = Mathf.MoveTowards(currentAnimSpeedZ, targetZ, 6.0f * Time.deltaTime);
                currentAnimStrafeX = Mathf.MoveTowards(currentAnimStrafeX, targetX, 6.0f * Time.deltaTime);

                animator.SetFloat(animSpeedParam, currentAnimSpeedZ);
                animator.SetFloat(animStrafeParam, currentAnimStrafeX);
            }
        
        
        
        
        }
        public void TriggerJumpAnimation()
        {
            if (animator != null)
            {
                animator.SetTrigger(animJumpTrigger);
            }
        }

        private void HandleRotation()
        {
            float mouseX = input.lookInput.x * mouseSensitivity;
            float mouseY = input.lookInput.y * mouseSensitivity;

            // Поворот всього тіла та камери за мишею
            transform.Rotate(Vector3.up * mouseX);

            // Рух голови в боки
            if (Mathf.Abs(mouseX) > 0.001f)
            {
                headYawOffset += mouseX * headTurnSensitivity;
            }
            else
            {
                headYawOffset = Mathf.Lerp(headYawOffset, 0f, Time.deltaTime * 6f);
            }

            headYawOffset = Mathf.Clamp(headYawOffset, -maxHeadTurn, maxHeadTurn);

            xRotation -= mouseY;
            xRotation = Mathf.Clamp(xRotation, -90f, 90f);

            float strafeTilt = useCameraTilt ? (-input.moveInput.x * strafeTiltAmount) : 0;
            // Додаємо кут нахилу піку (currentLeanAngle) до загального нахилу камери
            float combinedTargetTilt = (useCameraTilt ? targetTilt : 0) + strafeTilt + currentLeanAngle;

            currentTilt = Mathf.SmoothDamp(currentTilt, combinedTargetTilt, ref tiltVelocity, 0.1f);
            playerCamera.localRotation = Quaternion.Euler(xRotation, 0, currentTilt);
        }

        public void UpdateVisuals()
        {
            if (!useFovKick)
            {
                targetFov = normalFov;
            }
            cam.fieldOfView = Mathf.SmoothDamp(cam.fieldOfView, targetFov, ref fovVelocity, 1f / fovChangeSpeed);

            originalCamY = Mathf.Lerp(originalCamY, targetCameraY, Time.deltaTime * 8f);

            float targetBobOffset = 0f;
            if (useHeadBob && characterController.velocity.magnitude > 0.1f && isGrounded)
            {
                bobTimer += Time.deltaTime * currentBobSpeed;
                targetBobOffset = Mathf.Sin(bobTimer) * currentBobIntensity;
            }
            else
            {
                bobTimer = Mathf.Lerp(bobTimer, 0, Time.deltaTime * 10f);
            }

            float desiredY = originalCamY + targetBobOffset;

            if (cameraShakeTimer > 0)
            {
                cameraShakeTimer -= Time.deltaTime;

                float normalizedTime = cameraShakeTimer / 0.4f;
                float shakeFactor = normalizedTime * normalizedTime * normalizedTime;

                float frontalImpact = Mathf.Abs(cameraShakeDirection.z) + 0.5f;
                float dipY = -cameraShakeIntensity * shakeFactor * frontalImpact;

                float sideImpact = cameraShakeDirection.x;
                float dipTilt = (cameraShakeIntensity * 15f) * sideImpact * shakeFactor;

                if (Mathf.Abs(sideImpact) < 0.1f)
                    dipTilt = (cameraShakeIntensity * 5f) * shakeFactor * (Mathf.PerlinNoise(Time.time, 0) > 0.5f ? 1 : -1);

                float rattle = (Mathf.PerlinNoise(Time.time * 30f, 0f) - 0.5f) * (cameraShakeIntensity * 0.2f) * shakeFactor;

                desiredY += dipY + rattle;
                currentTilt += dipTilt + (rattle * 5f);
            }

            float smoothedY = Mathf.Lerp(cameraParent.localPosition.y, desiredY, Time.deltaTime * 15f);

            // Плавний зсув камери вбік при піку (currentLeanOffset)
            float smoothedX = Mathf.Lerp(cameraParent.localPosition.x, originalCamX + currentLeanOffset, Time.deltaTime * 15f);

            cameraParent.localPosition = new Vector3(smoothedX, smoothedY, cameraParent.localPosition.z);
        }

        [HideInInspector] public Vector3 cameraShakeDirection;
        public void TriggerCameraShake(float intensity, float duration, Vector3 direction = default)
        {
            cameraShakeIntensity = intensity;
            cameraShakeTimer = duration;
            cameraShakeDirection = direction.normalized;
        }

        public bool HasCeiling()
        {
            float radius = characterController.radius * 0.9f;
            Vector3 origin = transform.position + Vector3.up * (characterController.height - radius);
            float checkDistance = standingCharacterControllerHeight - characterController.height + 0.1f;

            return Physics.SphereCast(origin, radius, Vector3.up, out _, checkDistance, groundMask, QueryTriggerInteraction.Ignore);
        }

        public bool CheckLedge(out Vector3 climbPosition)
        {
            climbPosition = Vector3.zero;
            if (currentLedgeCooldown > 0) return false;

            RaycastHit wallHit;
            Vector3 wallOrigin = transform.position + Vector3.up * 1.5f;

            if (Physics.Raycast(wallOrigin, transform.forward, out wallHit, ledgeDetectionDistance, ledgeLayer, QueryTriggerInteraction.Ignore))
            {
                Vector3 ledgeOrigin = wallOrigin + Vector3.up * 0.6f + transform.forward * 0.2f;
                RaycastHit ledgeHit;

                if (!Physics.Raycast(ledgeOrigin, transform.forward, 0.5f, groundMask))
                {
                    if (Physics.Raycast(ledgeOrigin + transform.forward * 0.4f, Vector3.down, out ledgeHit, 1f, groundMask))
                    {
                        climbPosition = ledgeHit.point + Vector3.up * 1f;
                        return true;
                    }
                }
            }
            return false;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (((1 << other.gameObject.layer) & waterMask) != 0)
            {
                isInWater = true;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (((1 << other.gameObject.layer) & waterMask) != 0)
            {
                isInWater = false;
            }
        }
    }
}