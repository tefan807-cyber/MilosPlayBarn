using UnityEngine;

/// <summary>
/// Optional Switch-specific controls layered on top of the existing MascotParts rig.
/// Does not alter AI, navigation, scenes, or the gameplay root.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(MascotParts))]
public sealed class SwitchMascotController : MonoBehaviour
{
    [Header("Existing mascot interface")]
    public MascotParts mascot;

    [Header("Switch mechanism")]
    public Transform switchLever;
    [Range(0f, 1f)] public float switchPosition = 0f;
    public float switchOffAngle = -27f;
    public float switchOnAngle = 27f;
    public float switchMoveSpeed = 8f;

    [Header("Cable clamp")]
    public Transform clampJawA;
    public Transform clampJawB;
    [Range(0f, 1f)] public float clampOpen = 0f;
    public float clampOpenAngle = 34f;
    public float clampMoveSpeed = 12f;

    [Header("Tail conduit")]
    public Transform tailBase;
    public Transform tailMid;
    public Transform tailTip;
    public float tailSwayDegrees = 5f;
    public float tailSwaySpeed = 1.4f;

    [Header("Flickering eye")]
    public Transform flickerEye;
    public Renderer flickerEyeRenderer;
    public Color eyeEmission = new Color(1f, 0.015f, 0.004f, 1f);
    public bool eyeFlickerEnabled = true;
    [Min(0f)] public float flickerChancePerSecond = 2.2f;

    [Header("Optional right-hand fingers")]
    public Transform finger1;
    public Transform finger2;
    public Transform finger3;
    public float fingerCurlDegrees = 42f;

    private Quaternion leverRest, jawARest, jawBRest;
    private Quaternion tailBaseRest, tailMidRest, tailTipRest;
    private Quaternion finger1Rest, finger2Rest, finger3Rest;
    private float clampTarget;
    private float switchTarget;
    private float nextFlickerTime;
    private bool flickerOn = true;
    private MaterialPropertyBlock propertyBlock;
    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    private static Transform FindDeep(Transform parent, string exactName)
    {
        if (parent == null) return null;
        if (parent.name == exactName) return parent;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform found = FindDeep(parent.GetChild(i), exactName);
            if (found != null) return found;
        }
        return null;
    }

    private void Reset()
    {
        mascot = GetComponent<MascotParts>();
        AutoBind();
    }

    private void Awake()
    {
        if (mascot == null) mascot = GetComponent<MascotParts>();
        AutoBind();

        if (mascot != null)
        {
            mascot.automaticWalking = true;
            mascot.strideMetres = 0.58f;
            mascot.fullWalkSpeed = 0.68f;
            mascot.legSwing = 17f;
            mascot.armSwing = 19f;
            mascot.kneeBend = 14f;
            mascot.elbowBend = 8f;
            mascot.jawOpenDegrees = 32f;
        }

        leverRest = Rest(switchLever);
        jawARest = Rest(clampJawA);
        jawBRest = Rest(clampJawB);
        tailBaseRest = Rest(tailBase);
        tailMidRest = Rest(tailMid);
        tailTipRest = Rest(tailTip);
        finger1Rest = Rest(finger1);
        finger2Rest = Rest(finger2);
        finger3Rest = Rest(finger3);

        switchTarget = switchPosition;
        clampTarget = clampOpen;
        propertyBlock = new MaterialPropertyBlock();
        if (flickerEyeRenderer == null && flickerEye != null)
            flickerEyeRenderer = flickerEye.GetComponentInChildren<Renderer>();
        SetEyeEmission(true);
        ScheduleFlicker();
    }

    /// <summary>Bind the named transform pivots exported in Switch.glb.</summary>
    public void AutoBind()
    {
        if (mascot == null) mascot = GetComponent<MascotParts>();
        if (mascot != null)
        {
            mascot.root = transform;
            mascot.BindParts();
        }
        if (switchLever == null) switchLever = FindDeep(transform, "SwitchLever");
        if (clampJawA == null) clampJawA = FindDeep(transform, "ClampJaw_A");
        if (clampJawB == null) clampJawB = FindDeep(transform, "ClampJaw_B");
        if (tailBase == null) tailBase = FindDeep(transform, "TailBase");
        if (tailMid == null) tailMid = FindDeep(transform, "TailMid");
        if (tailTip == null) tailTip = FindDeep(transform, "TailTip");
        if (flickerEye == null) flickerEye = FindDeep(transform, "FlickerEye");
        if (finger1 == null) finger1 = FindDeep(transform, "Finger_R_1");
        if (finger2 == null) finger2 = FindDeep(transform, "Finger_R_2");
        if (finger3 == null) finger3 = FindDeep(transform, "Finger_R_3");
    }

    private static Quaternion Rest(Transform t) => t == null ? Quaternion.identity : t.localRotation;

    /// <summary>Existing locomotion surface; amount below zero restores automatic motion detection.</summary>
    public void SetWalking(float amount)
    {
        if (mascot != null) mascot.SetWalking(amount);
    }

    /// <summary>0 = OFF detent, 1 = ON detent. The lever moves around its real hinge pivot.</summary>
    public void SetSwitchPosition(float amount)
    {
        switchTarget = Mathf.Clamp01(amount);
    }

    public void ToggleSwitch()
    {
        SetSwitchPosition(switchTarget < 0.5f ? 1f : 0f);
    }

    /// <summary>0 = clamp closed, 1 = clamp jaws spread open.</summary>
    public void SetClampOpen(float amount)
    {
        clampTarget = Mathf.Clamp01(amount);
    }

    /// <summary>Use the shared MascotParts jaw interface and snap the clamp forward.</summary>
    public void Lunge(float amount)
    {
        float a = Mathf.Clamp01(amount);
        if (mascot != null) mascot.Lunge(a);
        SetClampOpen(a);
        if (a > 0.8f) SetSwitchPosition(1f);
    }

    public void SetRightHandGrip(float amount)
    {
        float a = Mathf.Clamp01(amount);
        RotateLocal(finger1, finger1Rest, Vector3.right, fingerCurlDegrees * a);
        RotateLocal(finger2, finger2Rest, Vector3.right, fingerCurlDegrees * a);
        RotateLocal(finger3, finger3Rest, Vector3.right, fingerCurlDegrees * a);
    }

    public void SetEyeFlicker(bool on)
    {
        flickerOn = on;
        SetEyeEmission(on);
    }

    private void SetEyeEmission(bool on)
    {
        if (flickerEyeRenderer == null || propertyBlock == null) return;
        flickerEyeRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor(EmissionColor, on ? eyeEmission : Color.black);
        propertyBlock.SetFloat("_Glow", on ? 0.9f : 0.06f);
        flickerEyeRenderer.SetPropertyBlock(propertyBlock);
    }

    private void ScheduleFlicker()
    {
        nextFlickerTime = Time.time + Random.Range(0.08f, 0.6f);
    }

    private static void RotateLocal(Transform t, Quaternion rest, Vector3 axis, float degrees)
    {
        if (t != null) t.localRotation = rest * Quaternion.AngleAxis(degrees, axis);
    }

    private void Update() => ApplyPose(Time.deltaTime);

    internal void ApplyPose(float dt)
    {
        clampOpen = Mathf.MoveTowards(clampOpen, clampTarget, dt * clampMoveSpeed);
        if (switchLever != null)
        {
            float angle = Mathf.Lerp(switchOffAngle, switchOnAngle, switchTarget);
            Quaternion target = leverRest * Quaternion.AngleAxis(angle, Vector3.right);
            switchLever.localRotation = Quaternion.Slerp(switchLever.localRotation, target, dt * switchMoveSpeed);
        }
        if (clampJawA != null)
            clampJawA.localRotation = Quaternion.Slerp(clampJawA.localRotation,
                jawARest * Quaternion.AngleAxis(-clampOpen * clampOpenAngle, Vector3.forward), dt * clampMoveSpeed);
        if (clampJawB != null)
            clampJawB.localRotation = Quaternion.Slerp(clampJawB.localRotation,
                jawBRest * Quaternion.AngleAxis(clampOpen * clampOpenAngle, Vector3.forward), dt * clampMoveSpeed);

        float sway = Mathf.Sin(Time.time * tailSwaySpeed) * tailSwayDegrees;
        RotateLocal(tailBase, tailBaseRest, Vector3.up, sway * 0.35f);
        RotateLocal(tailMid, tailMidRest, Vector3.up, sway * 0.70f);
        RotateLocal(tailTip, tailTipRest, Vector3.up, sway);

        if (eyeFlickerEnabled && Time.time >= nextFlickerTime)
        {
            bool on = Random.value > 0.28f;
            if (on != flickerOn) SetEyeFlicker(on);
            ScheduleFlicker();
        }
    }
}
