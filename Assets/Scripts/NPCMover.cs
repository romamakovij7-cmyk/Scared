using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(NavMeshAgent))]
public class HuggyNPC : MonoBehaviour
{
    [Header("Гравець (Easy Peasy FPC)")]
    public Transform player;
    public Transform playerAimPoint;
    public Camera playerCamera;

    [Tooltip("Скрипти гравця, які вимикаються під час скрімера і вмикаються при відновленні")]
    public MonoBehaviour[] playerScriptsToDisable;

    [Header("Частота перевірок у Update (не щокадру)")]
    public float senseInterval = 0.08f;

    [Header("Зір (Raycast з очей)")]
    public Transform eyeOrigin;
    public float sightRange = 35f;
    [Range(15f, 180f)]
    public float viewAngle = 140f;
    public LayerMask obstacleMask = ~0;

    [Header("Слух (відкритий простір vs за стінкою)")]
    public float hearRadiusOpen = 40f;
    public float hearRadiusBehindWall = 35f;
    public float minMoveSpeed = 0.005f;
    public KeyCode[] quietKeys = { KeyCode.LeftShift, KeyCode.LeftControl };

    [Header("Радіус утримання в лабіринті")]
    [Tooltip("У цьому радіусі він не губить гравця навіть за стіною та без кроків")]
    public float mazeTrackRadius = 22f;

    [Header("Ціль та перевірка приходу")]
    public float targetSnapRadius = 8f;
    public float arriveDistance = 0.75f;
    public float destinationUpdateThreshold = 0.15f;

    [Header("Швидкість та зупинка")]
    public float walkSpeed = 1.5f;
    public float chaseSpeed = 3.2f;
    public float stopDistance = 2f;
    public float turnSpeed = 9f;

    [Header("Аніматор (2D Blend Tree: Strafe / Speed)")]
    public Animator animator;
    public string strafeParam = "Strafe";
    public string speedParam = "Speed";
    public string attackTrigger = "Attack";
    public float speedAnimMultiplier = 0.7f;
    public float animDampTime = 0.12f;

    [Header("Кастомний звук скрімера")]
    public AudioSource audioSource;
    public AudioClip jumpscareSound;
    public AudioClip[] randomJumpscareSounds;
    [Range(0f, 1f)]
    public float jumpscareVolume = 1f;
    [Range(0.5f, 1.5f)]
    public float jumpscarePitch = 1f;
    public bool play2DDirectlyToPlayer = true;

    [Header("Скрімер та відновлення (Respawn)")]
    public Transform jumpscareCameraPoint;
    public float jumpscareDuration = 1.3f;
    public float shakeIntensity = 0.18f;
    public float fovPunchAmount = -18f;
    public bool respawnPlayer = true;
    public Transform respawnPoint;
    public float respawnDelay = 1.1f;
    public float fadeInDuration = 0.5f;
    public bool lockCursorOnRespawn = true;
    public bool reloadSceneOnDeath = false;

    [Header("Бродіння (коли спокійний)")]
    public float wanderRadius = 10f;
    public float waitAtPointTime = 1.8f;

    [Header("Дебаг у консоль")]
    public bool debugLogs = false;

    private NavMeshAgent agent;
    private CharacterController playerCC;
    private Vector3 lastPlayerPos;
    private Vector3 targetPos;
    private Vector3 currentSetDestination;
    private bool hasSetDestination;

    private float senseTimer;
    private float waitTimer;
    private float accumulatedMoveDist;

    private bool isChasing;
    private bool canSeeNow;
    private bool isBusyWithJumpscareOrRespawn;

    private Vector3 startPlayerPos;
    private Quaternion startPlayerRot;
    private Vector3 startCamLocalPos;
    private Quaternion startCamLocalRot;
    private float startCamFov = 60f;
    private Vector3 startNpcPos;
    private Quaternion startNpcRot;

    private Color overlayColor = Color.clear;
    private int strafeHash;
    private int speedHash;
    private bool hasAttackTrigger;

    private bool AgentReady =>
        agent != null &&
        agent.enabled &&
        gameObject.activeInHierarchy &&
        agent.isOnNavMesh;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (player != null && playerCamera == null)
            playerCamera = player.GetComponentInChildren<Camera>();
        if (playerCamera == null)
            playerCamera = Camera.main;

        strafeHash = Animator.StringToHash(strafeParam);
        speedHash = Animator.StringToHash(speedParam);

        if (animator != null && !string.IsNullOrEmpty(attackTrigger))
        {
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.name == attackTrigger && p.type == AnimatorControllerParameterType.Trigger)
                {
                    hasAttackTrigger = true;
                    break;
                }
            }
        }

        if (player == null)
        {
            Debug.LogWarning("Признач Player в Inspector!");
            enabled = false;
            return;
        }

        playerCC = player.GetComponentInChildren<CharacterController>();
        lastPlayerPos = player.position;
        targetPos = GetSnappedNavPos(player.position);

        startPlayerPos = player.position;
        startPlayerRot = player.rotation;
        startNpcPos = transform.position;
        startNpcRot = transform.rotation;

        if (playerCamera != null)
        {
            startCamLocalPos = playerCamera.transform.localPosition;
            startCamLocalRot = playerCamera.transform.localRotation;
            startCamFov = playerCamera.fieldOfView;
        }

        if (AgentReady)
        {
            agent.isStopped = false;
            agent.speed = walkSpeed;
            SetNewWanderPoint();
        }
    }

    void Update()
    {
        if (isBusyWithJumpscareOrRespawn || player == null || !AgentReady)
        {
            UpdateAnimatorSafe(Vector3.zero);
            return;
        }

        Vector3 frameDelta = player.position - lastPlayerPos;
        frameDelta.y = 0f;
        accumulatedMoveDist += frameDelta.magnitude;
        lastPlayerPos = player.position;

        float distToPlayer = Vector3.Distance(transform.position, player.position);

        if (isChasing && distToPlayer <= stopDistance && !IsWallBetween(GetEyePos(), GetPlayerPos()))
        {
            StopAgentCompletely();
            RotateTowards(player.position);
            StartCoroutine(JumpscareAndRespawn());
            UpdateAnimatorSafe(Vector3.zero);
            return;
        }

        senseTimer += Time.deltaTime;
        if (senseTimer >= senseInterval)
        {
            float dt = senseTimer;
            senseTimer = 0f;
            TickSensesAndAI(distToPlayer, dt);
        }

        UpdateAnimatorSafe(agent.velocity);
    }

    private void TickSensesAndAI(float distToPlayer, float dt)
    {
        float safeDt = Mathf.Max(dt, 0.0001f);
        float moveSpeedFromPos = accumulatedMoveDist / safeDt;
        accumulatedMoveDist = 0f;

        float ccSpeed = 0f;
        if (playerCC != null)
        {
            Vector3 v = playerCC.velocity;
            v.y = 0f;
            ccSpeed = v.magnitude;
        }

        float playerSpeed = Mathf.Max(moveSpeedFromPos, ccSpeed);
        bool moveKeysPressed =
            Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.005f ||
            Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.005f;

        bool playerMoving = playerSpeed > minMoveSpeed || moveKeysPressed;
        bool quietHeld = IsQuietKeyHeld();

        bool wallBetween = IsWallBetween(GetEyePos(), GetPlayerPos());
        canSeeNow = CheckLineOfSight(distToPlayer, wallBetween);

        float effectiveHearRadius = wallBetween ? hearRadiusBehindWall : hearRadiusOpen;
        bool hearsNow = distToPlayer <= effectiveHearRadius && playerMoving && !quietHeld;
        bool inMazeRadius = isChasing && distToPlayer <= mazeTrackRadius;

        if (canSeeNow || hearsNow || inMazeRadius)
        {
            // У радіусі лабіринту (навіть за стіною) або при виявленні — тримає і оновлює точку
            targetPos = GetSnappedNavPos(player.position);
            isChasing = true;
            agent.isStopped = false;
            agent.speed = chaseSpeed;

            if (!hasSetDestination || (currentSetDestination - targetPos).sqrMagnitude >= destinationUpdateThreshold * destinationUpdateThreshold)
            {
                currentSetDestination = targetPos;
                hasSetDestination = true;
                agent.SetDestination(targetPos);
            }
        }
        else if (isChasing)
        {
            // Поза радіусом — доходить до останньої зафіксованої точки
            agent.isStopped = false;
            agent.speed = chaseSpeed;

            if (!hasSetDestination || (currentSetDestination - targetPos).sqrMagnitude >= 0.04f)
            {
                currentSetDestination = targetPos;
                hasSetDestination = true;
                agent.SetDestination(targetPos);
            }

            bool reachedTarget = !agent.pathPending &&
                                 agent.hasPath &&
                                 agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, 0.25f) + arriveDistance;

            float distToTarget = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(targetPos.x, 0f, targetPos.z)
            );

            if (reachedTarget || distToTarget <= arriveDistance)
            {
                if (debugLogs)
                    Debug.Log("[HuggyNPC] Дійшов до точки поза радіусом, гравця нема — скидаю погоню");

                isChasing = false;
                hasSetDestination = false;
                waitTimer = 0f;
                agent.speed = walkSpeed;
                SetNewWanderPoint();
            }
        }
        else
        {
            agent.isStopped = false;
            agent.speed = walkSpeed;
            WanderTick(dt);
        }

        if (debugLogs && isChasing)
        {
            Debug.Log($"[HuggyNPC] CHASE | see={canSeeNow} | hear={hearsNow} | maze={inMazeRadius} | rem={agent.remainingDistance:F1}");
        }
    }

    private Vector3 GetSnappedNavPos(Vector3 rawPos)
    {
        if (NavMesh.SamplePosition(rawPos, out NavMeshHit hit, targetSnapRadius, NavMesh.AllAreas))
            return hit.position;
        return rawPos;
    }

    private void StopAgentCompletely()
    {
        if (!AgentReady) return;
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        agent.ResetPath();
        hasSetDestination = false;
    }

    private bool IsWallBetween(Vector3 origin, Vector3 target)
    {
        Vector3 toTarget = target - origin;
        float dist = toTarget.magnitude;
        if (dist <= 0.01f) return false;

        Vector3 dir = toTarget / dist;
        RaycastHit[] hits = Physics.RaycastAll(origin, dir, dist, obstacleMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits.Length; i++)
        {
            Transform hitTr = hits[i].transform;
            if (hitTr == player || hitTr.IsChildOf(player) ||
                hitTr == transform || hitTr.IsChildOf(transform))
            {
                continue;
            }
            return true;
        }

        return false;
    }

    private bool CheckLineOfSight(float distToPlayer, bool wallBetween)
    {
        if (wallBetween || distToPlayer > sightRange || player == null)
            return false;

        Vector3 origin = GetEyePos();
        Vector3 target = GetPlayerPos();
        Vector3 dir = (target - origin).normalized;
        Vector3 fwd = eyeOrigin != null ? eyeOrigin.forward : transform.forward;

        return Vector3.Angle(fwd, dir) <= viewAngle * 0.5f;
    }

    private Vector3 GetEyePos() =>
        eyeOrigin != null ? eyeOrigin.position : transform.position + Vector3.up * 1.6f;

    private Vector3 GetPlayerPos() =>
        playerAimPoint != null ? playerAimPoint.position : player.position + Vector3.up * 1.2f;

    private void RotateTowards(Vector3 worldPos)
    {
        Vector3 dir = worldPos - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
        }
    }

    private void WanderTick(float dt)
    {
        if (!AgentReady || agent.pathPending) return;

        if (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance + 0.3f)
        {
            waitTimer += dt;
            if (waitTimer >= waitAtPointTime)
            {
                waitTimer = 0f;
                SetNewWanderPoint();
            }
        }
    }

    private void SetNewWanderPoint()
    {
        if (!AgentReady) return;

        Vector3 rand = transform.position + Random.insideUnitSphere * wanderRadius;
        if (NavMesh.SamplePosition(rand, out NavMeshHit hit, wanderRadius, NavMesh.AllAreas))
        {
            agent.isStopped = false;
            hasSetDestination = false;
            agent.SetDestination(hit.position);
        }
    }

    private bool IsQuietKeyHeld()
    {
        if (quietKeys == null) return false;
        for (int i = 0; i < quietKeys.Length; i++)
        {
            if (Input.GetKey(quietKeys[i]))
                return true;
        }
        return false;
    }

    private void UpdateAnimatorSafe(Vector3 worldVel)
    {
        if (animator == null) return;

        if (!AgentReady || agent.isStopped || worldVel.sqrMagnitude < 0.01f)
        {
            animator.SetFloat(strafeHash, 0f, animDampTime, Time.deltaTime);
            animator.SetFloat(speedHash, 0f, animDampTime, Time.deltaTime);
            return;
        }

        Vector3 localVel = transform.InverseTransformDirection(worldVel);
        float strafe = Mathf.Clamp(localVel.x * speedAnimMultiplier, -1f, 1f);
        float speed = Mathf.Clamp(localVel.z * speedAnimMultiplier, -1.5f, 2f);

        animator.SetFloat(strafeHash, strafe, animDampTime, Time.deltaTime);
        animator.SetFloat(speedHash, speed, animDampTime, Time.deltaTime);
    }

    private void PlayJumpscareSound()
    {
        AudioClip clip = null;

        if (randomJumpscareSounds != null && randomJumpscareSounds.Length > 0)
        {
            int startIdx = Random.Range(0, randomJumpscareSounds.Length);
            for (int i = 0; i < randomJumpscareSounds.Length; i++)
            {
                AudioClip candidate = randomJumpscareSounds[(startIdx + i) % randomJumpscareSounds.Length];
                if (candidate != null)
                {
                    clip = candidate;
                    break;
                }
            }
        }

        if (clip == null)
            clip = jumpscareSound;

        if (clip == null)
            return;

        if (play2DDirectlyToPlayer)
        {
            GameObject go = new GameObject("JumpscareAudio");
            DontDestroyOnLoad(go);
            AudioSource src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.volume = jumpscareVolume;
            src.pitch = jumpscarePitch;
            src.spatialBlend = 0f;
            src.Play();
            Destroy(go, clip.length / Mathf.Max(jumpscarePitch, 0.1f) + 0.25f);
        }
        else if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.pitch = jumpscarePitch;
            audioSource.spatialBlend = 1f;
            audioSource.PlayOneShot(clip, jumpscareVolume);
        }
        else
        {
            AudioSource.PlayClipAtPoint(clip, transform.position, jumpscareVolume);
        }
    }

    private IEnumerator JumpscareAndRespawn()
    {
        isBusyWithJumpscareOrRespawn = true;
        isChasing = false;
        canSeeNow = false;
        hasSetDestination = false;
        accumulatedMoveDist = 0f;

        if (AgentReady)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            agent.ResetPath();
        }
        if (agent != null)
            agent.enabled = false;

        if (animator != null)
        {
            animator.SetFloat(strafeHash, 0f);
            animator.SetFloat(speedHash, 0f);
            if (hasAttackTrigger)
                animator.SetTrigger(attackTrigger);
        }

        SetPlayerScripts(false);

        Vector3 lookDir = player.position - transform.position;
        lookDir.y = 0f;
        if (lookDir.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(lookDir);

        PlayJumpscareSound();

        Vector3 camPos;
        Quaternion camRot;
        if (jumpscareCameraPoint != null)
        {
            camPos = jumpscareCameraPoint.position;
            camRot = jumpscareCameraPoint.rotation;
        }
        else
        {
            camPos = transform.position + Vector3.up * 1.55f + transform.forward * 0.9f;
            camRot = Quaternion.LookRotation((transform.position + Vector3.up * 1.5f) - camPos);
        }

        float baseFov = playerCamera != null ? playerCamera.fieldOfView : startCamFov;
        float t = 0f;
        overlayColor = new Color(0.75f, 0f, 0f, 0.85f);

        while (t < jumpscareDuration)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / jumpscareDuration);

            if (p < 0.35f)
                overlayColor = new Color(0.75f, 0f, 0f, Mathf.Lerp(0.85f, 0f, p / 0.35f));
            else
                overlayColor = new Color(0f, 0f, 0f, Mathf.Lerp(0f, 1f, (p - 0.35f) / 0.65f));

            if (playerCamera != null)
            {
                playerCamera.fieldOfView = Mathf.Clamp(baseFov + Mathf.Sin(p * Mathf.PI) * fovPunchAmount, 25f, 110f);

                Vector3 posShake = new Vector3(
                    Random.Range(-1f, 1f) * shakeIntensity,
                    Random.Range(-1f, 1f) * shakeIntensity,
                    Random.Range(-0.5f, 0.5f) * shakeIntensity * 0.5f
                );
                Quaternion rotShake = Quaternion.Euler(
                    Random.Range(-1f, 1f) * 6f,
                    Random.Range(-1f, 1f) * 6f,
                    Random.Range(-1f, 1f) * 8f
                );

                playerCamera.transform.position = Vector3.Lerp(playerCamera.transform.position, camPos + posShake, 25f * Time.deltaTime);
                playerCamera.transform.rotation = camRot * rotShake;
            }

            yield return null;
        }

        overlayColor = Color.black;

        if (reloadSceneOnDeath)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            yield break;
        }

        if (!respawnPlayer)
        {
            if (player != null) player.gameObject.SetActive(false);
            overlayColor = Color.clear;
            isBusyWithJumpscareOrRespawn = false;
            yield break;
        }

        if (respawnDelay > 0f)
            yield return new WaitForSeconds(respawnDelay);

        RestoreAll();

        if (fadeInDuration > 0f)
        {
            float fadeT = 0f;
            while (fadeT < fadeInDuration)
            {
                fadeT += Time.deltaTime;
                overlayColor = new Color(0f, 0f, 0f, Mathf.Lerp(1f, 0f, Mathf.Clamp01(fadeT / fadeInDuration)));
                yield return null;
            }
        }

        overlayColor = Color.clear;
        isBusyWithJumpscareOrRespawn = false;
    }

    private void RestoreAll()
    {
        if (player != null)
        {
            player.gameObject.SetActive(true);

            Vector3 spawnPos = respawnPoint != null ? respawnPoint.position : startPlayerPos;
            Quaternion spawnRot = respawnPoint != null ? respawnPoint.rotation : startPlayerRot;

            bool ccEnabled = false;
            if (playerCC != null)
            {
                ccEnabled = playerCC.enabled;
                playerCC.enabled = false;
            }

            player.SetPositionAndRotation(spawnPos, spawnRot);
            lastPlayerPos = player.position;
            targetPos = GetSnappedNavPos(player.position);
            accumulatedMoveDist = 0f;

            if (playerCC != null)
                playerCC.enabled = ccEnabled;
        }

        if (playerCamera != null)
        {
            playerCamera.fieldOfView = startCamFov;
            if (player != null && playerCamera.transform.IsChildOf(player))
            {
                playerCamera.transform.localPosition = startCamLocalPos;
                playerCamera.transform.localRotation = startCamLocalRot;
            }
        }

        if (agent != null)
        {
            agent.enabled = true;
            if (agent.isOnNavMesh)
                agent.Warp(startNpcPos);
            else
                transform.position = startNpcPos;
        }

        transform.rotation = startNpcRot;
        hasSetDestination = false;
        waitTimer = 0f;
        senseTimer = 0f;
        canSeeNow = false;

        if (AgentReady)
        {
            agent.isStopped = false;
            agent.speed = walkSpeed;
            SetNewWanderPoint();
        }

        if (animator != null)
        {
            animator.SetFloat(strafeHash, 0f);
            animator.SetFloat(speedHash, 0f);
        }

        SetPlayerScripts(true);

        if (lockCursorOnRespawn)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void SetPlayerScripts(bool enabledState)
    {
        if (playerScriptsToDisable == null) return;
        for (int i = 0; i < playerScriptsToDisable.Length; i++)
        {
            if (playerScriptsToDisable[i] != null)
                playerScriptsToDisable[i].enabled = enabledState;
        }
    }

    void OnGUI()
    {
        if (overlayColor.a <= 0.001f) return;
        Color old = GUI.color;
        GUI.color = overlayColor;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = old;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, hearRadiusOpen);

        Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, hearRadiusBehindWall);

        Gizmos.color = new Color(0.8f, 0.3f, 1f, 0.85f);
        Gizmos.DrawWireSphere(transform.position, mazeTrackRadius);

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, stopDistance);

        Vector3 eye = GetEyePos();
        Vector3 fwd = eyeOrigin != null ? eyeOrigin.forward : transform.forward;
        float half = viewAngle * 0.5f;

        Gizmos.color = new Color(1f, 0.5f, 0f, 0.9f);
        Gizmos.DrawWireSphere(eye, sightRange);
        Gizmos.DrawLine(eye, eye + Quaternion.Euler(0f, -half, 0f) * fwd * sightRange);
        Gizmos.DrawLine(eye, eye + Quaternion.Euler(0f, half, 0f) * fwd * sightRange);
    }
}