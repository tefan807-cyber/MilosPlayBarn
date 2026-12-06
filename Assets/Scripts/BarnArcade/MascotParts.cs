using System;
using UnityEngine;

/// <summary>Rigid articulated mascot. Does not move the gameplay root, change AI or use an Animator.</summary>
[DisallowMultipleComponent]
public sealed class MascotParts : MonoBehaviour
{
    // Lowercase fields and PascalCase aliases for callers using either convention.
    public Transform root;
    public Transform head;
    public Transform Root { get { return root; } set { root = value; } }
    public Transform Head { get { return head; } set { head = value; } }
    public Transform hips, spine, jaw;
    public Transform upperArmL, upperArmR, forearmL, forearmR;
    public Transform handL, handR, thighL, thighR, shinL, shinR, footL, footR;
    public Transform[] wheels = new Transform[0];
    [Tooltip("Automatically animate when another component moves the root in world space.")]
    public bool automaticWalking = true;
    [Min(0.01f)] public float strideMetres = 0.85f;
    [Min(0.01f)] public float fullWalkSpeed = 0.8f;
    [Min(0f)] public float armSwing = 25f, legSwing = 24f, kneeBend = 22f, elbowBend = 12f;
    public float jawOpenDegrees = 45f;
    [Min(0f)] public float lungeHoldSeconds = 0.18f;
    [Min(0f)] public float lungeReturnSpeed = 5f;
    [Min(0.001f)] public float wheelRadius = 0.064f;
    private Quaternion armL0, armR0, foreL0, foreR0, thighL0, thighR0, shinL0, shinR0, footL0, footR0, jaw0;
    private Quaternion[] wheel0;
    private Vector3 lastPosition;
    private float phase, blend, lunge, lastLungeTime, wheelAngle;
    private float manualWalk = -1f;
    private bool ready;

    private static Transform FindNamed(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        for (int i = 0; i < parent.childCount; ++i)
        {
            Transform result = FindNamed(parent.GetChild(i), name);
            if (result != null) return result;
        }
        return null;
    }
    private void Bind(ref Transform field, string name)
    {
        if (field == null || field.name != name || !field.IsChildOf(transform)) field = FindNamed(transform, name);
    }
    /// <summary>Bind exact exported node names, including inside an importer wrapper.</summary>
    public bool BindParts()
    {
        if (root == null) root = transform;
        Bind(ref hips, "Hips"); Bind(ref spine, "Spine"); Bind(ref head, "Head"); Bind(ref jaw, "Jaw");
        Bind(ref upperArmL, "UpperArm_L"); Bind(ref upperArmR, "UpperArm_R");
        Bind(ref forearmL, "Forearm_L"); Bind(ref forearmR, "Forearm_R");
        Bind(ref handL, "Hand_L"); Bind(ref handR, "Hand_R");
        Bind(ref thighL, "Thigh_L"); Bind(ref thighR, "Thigh_R");
        Bind(ref shinL, "Shin_L"); Bind(ref shinR, "Shin_R");
        Bind(ref footL, "Foot_L"); Bind(ref footR, "Foot_R");
        var wheelList = new System.Collections.Generic.List<Transform>();
        foreach (string n in new[] {"Wheel_L_Inner", "Wheel_L_Outer", "Wheel_R_Inner", "Wheel_R_Outer"})
        { Transform w = FindNamed(transform, n); if (w != null) wheelList.Add(w); }
        wheels = wheelList.ToArray();
        return hips && spine && head && jaw && upperArmL && upperArmR && forearmL && forearmR && handL && handR && thighL && thighR && shinL && shinR && footL && footR;
    }
    private void Reset()
    {
        root = transform;
        BindParts();
        foreach (string n in new[] { "Barnaby", "Pip", "Hollow", "Milo" })
            if (FindNamed(transform,n) != null) { ConfigureFor(n); break; }
        if (wheels.Length > 0) ConfigureFor("Pip");
    }
    public void ConfigureFor(string n)
    {
        if (n == "Barnaby") { strideMetres=.95f; fullWalkSpeed=.7f; legSwing=23f; armSwing=18f; jawOpenDegrees=38f; }
        if (n == "Pip") { strideMetres=.38f; fullWalkSpeed=1.0f; legSwing=8f; kneeBend=8f; armSwing=32f; jawOpenDegrees=-48f; wheelRadius=.06391f; }
        if (n == "Hollow") { strideMetres=.72f; fullWalkSpeed=.7f; legSwing=17f; armSwing=20f; kneeBend=12f; elbowBend=8f; jawOpenDegrees=30f; }
        if (n == "Milo") { strideMetres=.82f; fullWalkSpeed=.8f; jawOpenDegrees=48f; }
    }
    private static Quaternion Rest(Transform t) { return t == null ? Quaternion.identity : t.localRotation; }
    private void Awake()
    {
        ready = BindParts();
        if (!ready) { Debug.LogError("MascotParts: missing articulated nodes on " + name, this); enabled = false; return; }
        armL0 = Rest(upperArmL); armR0 = Rest(upperArmR); foreL0 = Rest(forearmL); foreR0 = Rest(forearmR);
        thighL0 = Rest(thighL); thighR0 = Rest(thighR); shinL0 = Rest(shinL); shinR0 = Rest(shinR);
        footL0 = Rest(footL); footR0 = Rest(footR); jaw0 = Rest(jaw);
        wheel0 = new Quaternion[wheels.Length]; for (int i = 0; i < wheels.Length; i++) wheel0[i] = Rest(wheels[i]);
    }
    private void OnEnable() { lastPosition = root == null ? transform.position : root.position; }
    private static void Pitch(Transform t, Quaternion rest, float degrees)
    { if (t != null) t.localRotation = rest * Quaternion.AngleAxis(degrees, Vector3.right); }
    /// <summary>Optional explicit walking amount [0,1]; negative restores automatic detection.</summary>
    public void SetWalking(float amount) { manualWalk = amount < 0f ? -1f : Mathf.Clamp01(amount); }
    /// <summary>Set jaw attack opening immediately (0 = rest; 1 = full). Never changes the AI/root.</summary>
    public void Lunge(float amount)
    {
        if (!ready) return;
        lunge = Mathf.Clamp01(amount); lastLungeTime = Time.time;
        Pitch(jaw, jaw0, jawOpenDegrees * lunge);
    }
    /// <summary>Deterministic transform pose; phase in radians, amplitude in [0,1].</summary>
    public void ApplyWalkPose(float radians, float amplitude)
    {
        if (!ready) return;
        float a = Mathf.Clamp01(amplitude), wave = Mathf.Sin(radians);
        float l = wave * a, r = -l;
        Pitch(thighL, thighL0, -legSwing*l); Pitch(thighR, thighR0, -legSwing*r);
        Pitch(upperArmL, armL0, armSwing*l); Pitch(upperArmR, armR0, armSwing*r);
        float kL = kneeBend*Mathf.Max(0f, -wave)*a, kR = kneeBend*Mathf.Max(0f, wave)*a;
        Pitch(shinL, shinL0, kL); Pitch(shinR, shinR0, kR);
        Pitch(footL, footL0, legSwing*l-kL); Pitch(footR, footR0, legSwing*r-kR);
        Pitch(forearmL, foreL0, -elbowBend*Mathf.Max(0f, wave)*a);
        Pitch(forearmR, foreR0, -elbowBend*Mathf.Max(0f, -wave)*a);
    }
    private void LateUpdate()
    {
        if (!ready || root == null) return;
        float dt = Time.deltaTime;
        Vector3 displacement = root.position - lastPosition; lastPosition = root.position;
        if (dt <= 0f) return;
        displacement.y = 0f;
        float distance = displacement.magnitude;
        if (distance > 1.5f) distance = 0f; // do not stride through a teleport
        float target = manualWalk >= 0f ? manualWalk : (automaticWalking ? Mathf.Clamp01(distance / (dt * fullWalkSpeed)) : 0f);
        blend = Mathf.MoveTowards(blend, target, dt*7f);
        float travelled = manualWalk >= 0f ? fullWalkSpeed*manualWalk*dt : distance;
        if (travelled > 0f) phase = Mathf.Repeat(phase + travelled/Mathf.Max(.01f, strideMetres)*2f*Mathf.PI, 2f*Mathf.PI);
        ApplyWalkPose(phase, blend);
        if (wheels.Length > 0)
        {
            wheelAngle = Mathf.Repeat(wheelAngle + travelled/Mathf.Max(.001f,wheelRadius)*Mathf.Rad2Deg, 360f);
            for (int i=0;i<wheels.Length;i++) Pitch(wheels[i],wheel0[i],wheelAngle);
        }
        if (Time.time - lastLungeTime > lungeHoldSeconds) lunge = Mathf.MoveTowards(lunge, 0f, dt*lungeReturnSpeed);
        Pitch(jaw, jaw0, jawOpenDegrees*lunge);
    }
}
