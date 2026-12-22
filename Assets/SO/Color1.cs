#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public class LaserObjectGenerator : EditorWindow
{
    [MenuItem("Tools/Створити об'єкт лазера (з анімацією)")]
    public static void CreateLaserObject()
    {
        // 1. Створюємо кореневий об'єкт лазера
        GameObject laserRoot = new GameObject("LaserBeam_Animated");
        Undo.RegisterCreatedObjectUndo(laserRoot, "Create Laser Object");

        // 2. Створюємо дочірній об'єкт променя з LineRenderer
        GameObject beamObj = new GameObject("BeamLine");
        beamObj.transform.SetParent(laserRoot.transform, false);

        LineRenderer lr = beamObj.AddComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.useWorldSpace = false;
        lr.SetPosition(0, Vector3.zero);
        lr.SetPosition(1, new Vector3(0f, 0f, 5f));
        lr.startWidth = 0.08f;
        lr.endWidth = 0.03f;

        Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
        if (shader != null)
        {
            Material mat = new Material(shader);
            mat.color = Color.cyan;
            lr.sharedMaterial = mat;
        }

        // 3. Створюємо папку та анімацію кліп
        string folderPath = "Assets/GeneratedLaser";
        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            AssetDatabase.CreateFolder("Assets", "GeneratedLaser");
        }

        AnimationClip fireClip = new AnimationClip();
        fireClip.legacy = false;

        // Анімація товщини променя через масштаб по X і Y (спалах і згасання за 0.25 сек)
        AnimationCurve scaleCurve = new AnimationCurve(
            new Keyframe(0.00f, 0.1f),
            new Keyframe(0.05f, 1.5f),
            new Keyframe(0.25f, 0.0f)
        );
        fireClip.SetCurve("BeamLine", typeof(Transform), "localScale.x", scaleCurve);
        fireClip.SetCurve("BeamLine", typeof(Transform), "localScale.y", scaleCurve);

        string clipPath = $"{folderPath}/LaserFireAnim.anim";
        AssetDatabase.CreateAsset(fireClip, clipPath);

        // 4. Створюємо AnimatorController з Idle та тригером "Fire"
        string controllerPath = $"{folderPath}/LaserAnimator.controller";
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        controller.AddParameter("Fire", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine rootStateMachine = controller.layers[0].stateMachine;
        AnimatorState idleState = rootStateMachine.AddState("Idle");
        AnimatorState fireState = rootStateMachine.AddState("Fire");
        fireState.motion = fireClip;
        rootStateMachine.defaultState = idleState;

        AnimatorStateTransition toFire = idleState.AddTransition(fireState);
        toFire.AddCondition(AnimatorConditionMode.If, 0, "Fire");
        toFire.hasExitTime = false;
        toFire.duration = 0f;

        AnimatorStateTransition backToIdle = fireState.AddTransition(idleState);
        backToIdle.hasExitTime = true;
        backToIdle.exitTime = 1f;
        backToIdle.duration = 0.05f;

        // 5. Вішаємо Animator на об'єкт лазера
        Animator animator = laserRoot.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;

        Selection.activeGameObject = laserRoot;
        Debug.Log("Створено об'єкт лазера з анімацією: LaserBeam_Animated");
    }
}
#endif