using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

// Pip only. No dependency on the game's AI classes or input package.
[DisallowMultipleComponent]
[DefaultExecutionOrder(10000)]
public sealed class PipSpecialJumpscare : MonoBehaviour
{
    public MascotParts parts;
    public Camera playerCamera;
    [Tooltip("Optional unobstructed dark staging point. Leave empty to approach from Pip’s current position.")]
    public Transform approachStart;
    [Tooltip("Assign the existing movement/look components and Pip chase controller. They are disabled only after the scare starts.")]
    public Behaviour[] disableDuringScare = new Behaviour[0];
    public AudioClip sc_pip, metalBreak;
    [Tooltip("Optional existing Game Over handler. If assigned, turn off the built-in overlay to avoid duplicate UI.")]
    public UnityEvent onGameOver = new UnityEvent();
    public bool builtInGameOver = true;
    public bool allowCameraShake = true, allowRedFlash = true;
    [Range(0,1)] public float volume = .65f;
    public const float Duration = 2.5f;
    public bool IsPlaying { get { return running; } }
    public float Progress => running ? Mathf.Clamp01((Time.unscaledTime - start) / Duration) : finished ? 1 : 0;
    private bool running, finished;
    private float start;
    private Vector3 cameraPosition, rootStart, forward;
    private Quaternion cameraRest;
    private Transform visualRoot, head, jaw, spine, neck, eye, dangling, eyeCable;
    private Transform[] shoulders = new Transform[2], elbows = new Transform[2], elbows2 = new Transform[2], hands = new Transform[2], thighs = new Transform[2], knees = new Transform[2], feet = new Transform[2];
    private Transform[,] fingers = new Transform[2,3];
    private readonly Dictionary<Transform,Quaternion> rest = new Dictionary<Transform,Quaternion>();
    private Vector3 eyeScale;
    private AudioSource voice, metal;
    private Light eyeLight;
    private Texture2D solid;
    private float flash, previousNearClip;
    private CursorLockMode previousLock;
    private bool previousVisible;
    private bool retrying, metalStarted;

    private Transform Find(string n) {
        foreach (Transform t in GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
        return null;
    }
    private Transform Track(string n) { Transform t=Find(n); if(t && !rest.ContainsKey(t)) rest.Add(t,t.localRotation); return t; }
    private void Pose(Transform t,float x=0,float y=0,float z=0) { if(t && rest.ContainsKey(t)) t.localRotation=rest[t]*Quaternion.Euler(x,y,z); }
    private bool Prepare() {
        if(!parts) parts=GetComponent<MascotParts>();
        if(!parts || !parts.BindParts()) return false;
        visualRoot=parts.root ? parts.root : transform;
        head=Track("Head"); jaw=Track("Jaw"); spine=Track("Spine"); neck=Track("Neck"); eye=Track("Eye_R"); eyeCable=Track("EyeCable_L"); dangling=Track("DanglingEye_L");
        for(int i=0;i<2;i++) {
            string s=i==0?"L":"R";
            shoulders[i]=Track("UpperArm_"+s); elbows[i]=Track("Forearm_"+s); elbows2[i]=Track("Elbow2_"+s); hands[i]=Track("Hand_"+s);
            thighs[i]=Track("Thigh_"+s); knees[i]=Track("Shin_"+s); feet[i]=Track("Foot_"+s);
            for(int k=0;k<3;k++) fingers[i,k]=Track("ClawFinger_"+s+"_"+(k+1));
        }
        return head && jaw && spine && neck && eye && dangling && shoulders[0] && shoulders[1] && elbows2[0] && elbows2[1];
    }
    private void Start() {
        if(!parts) parts=GetComponent<MascotParts>();
        if (parts) TuneWalk(parts);
    }
    public static void TuneWalk(MascotParts rig)
    {
        rig.strideMetres = .62f;
        rig.fullWalkSpeed = 1.25f;
        rig.legSwing = 34f;
        rig.kneeBend = 35f;
        rig.armSwing = 28f;
        rig.elbowBend = 20f;
        rig.jawOpenDegrees = 65f;
    }
    // Connect the existing Pip-specific capture event to this method, or call from its existing branch.
    public void Play() { TryPlay(playerCamera ? playerCamera : Camera.main); }
    public bool TryPlay(Camera cam) {
        if(running || finished || !cam || !Prepare()) return false;
        playerCamera=cam; running=true; start=Time.unscaledTime;
        cameraPosition=cam.transform.position; cameraRest=cam.transform.rotation;
        previousNearClip=cam.nearClipPlane;cam.nearClipPlane=Mathf.Min(previousNearClip,.035f);
        previousLock=Cursor.lockState; previousVisible=Cursor.visible;
        rootStart=approachStart ? approachStart.position : visualRoot.position;
        Vector3 d=cameraPosition-rootStart; d.y=0;
        forward=d.sqrMagnitude>.001f?d.normalized:visualRoot.forward;
        // Stop only this mascot's navigation/pose driver and explicitly supplied player controls.
        NavMeshAgent agent=GetComponentInParent<NavMeshAgent>(); if(agent) { if(agent.isOnNavMesh) agent.isStopped=true; agent.enabled=false; }
        if(disableDuringScare==null || disableDuringScare.Length==0) Debug.LogWarning("Pip scare: assign the player movement/look and existing chase/capture behaviours to disableDuringScare.",this);
        foreach(Behaviour x in disableDuringScare ?? new Behaviour[0]) if(x && x!=this && x!=cam) x.enabled=false;
        parts.SetWalking(0); parts.enabled=false; visualRoot.position=rootStart;
        // Cache neutral transforms after clearing walk pose, so the scare starts from a stable pose.
        parts.ApplyWalkPose(0,0);
        parts.Lunge(0);
        foreach(Transform t in new List<Transform>(rest.Keys)) rest[t]=t.localRotation;
        eyeScale=eye.localScale;
        Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false;
        voice=MakeAudio(sc_pip); metal=MakeAudio(metalBreak);
        if(voice) voice.Play();
        GameObject lightObj=new GameObject("Pip scare red eye light"); lightObj.transform.SetParent(eye,false);
        eyeLight=lightObj.AddComponent<Light>(); eyeLight.type=LightType.Point; eyeLight.color=new Color(1f,.015f,.01f); eyeLight.range=2.4f; eyeLight.intensity=.15f;
        solid=new Texture2D(1,1,TextureFormat.RGBA32,false);solid.SetPixel(0,0,Color.white);solid.Apply();
        return true;
    }
    private AudioSource MakeAudio(AudioClip clip) {
        if(!clip)return null;
        AudioSource a=head.gameObject.AddComponent<AudioSource>(); a.clip=clip; a.playOnAwake=false;a.spatialBlend=1f;a.dopplerLevel=0;a.rolloffMode=AudioRolloffMode.Logarithmic;a.minDistance=2f;a.maxDistance=25f;a.volume=volume;return a;
    }
    private static float Ease(float t) { t=Mathf.Clamp01(t);return t*t*(3-2*t); }
    private void LateUpdate() {
        if(!running || !playerCamera || !visualRoot)return;
        float t=Time.unscaledTime-start;
        if(t>=Duration) { EndScare(); return; }
        float run=Ease((t-.08f)/1.37f), rise=Ease((t-1.20f)/.42f), strike=Ease((t-1.48f)/.42f);
        float crouch=Ease(t/.18f)*(1-rise), wave=Mathf.Sin(t*24f), snap=Mathf.Sin(t*39f)*Mathf.Exp(-Mathf.Max(0,t-1.5f)*5f);
        Vector3 near=cameraPosition-forward*.64f; near.y=rootStart.y;
        // Approach the locked camera, then bring the head to a close but non-clipping distance.
        visualRoot.rotation=Quaternion.LookRotation(forward,Vector3.up);
        visualRoot.position=Vector3.Lerp(rootStart,near,run)-Vector3.up*(.19f*crouch);
        Pose(spine,65*crouch-12*strike);Pose(neck,-35*crouch+8*strike);Pose(head,-24*crouch-8*strike,8*snap*(1-rise),(-15+32*strike)+7*snap*crouch);
        Pose(jaw,10*crouch+78*strike);
        for(int i=0;i<2;i++) {
            float sign=i==0?1:-1, w=wave*sign;
            Pose(shoulders[i],(-65+36*w)*crouch-75*strike,0,sign*18*strike);
            Pose(elbows[i],(-25-23*w)*crouch-15*strike);Pose(elbows2[i],35*crouch-12*strike);Pose(hands[i],-12*crouch);
            Pose(thighs[i],(-45+35*w)*crouch);Pose(knees[i],(65-20*w)*crouch);Pose(feet[i],-24*crouch);
            for(int k=0;k<3;k++) { float a=k*120f*Mathf.Deg2Rad;Pose(fingers[i,k],Mathf.Sin(a)*28*strike,0,Mathf.Cos(a)*28*strike); }
        }
        Pose(eyeCable,18*wave*crouch+12*snap,0,15*snap);Pose(dangling,12*snap,0,12*wave*(1-rise));
        eye.localScale=eyeScale*(1+1.1f*strike); if(eyeLight)eyeLight.intensity=Mathf.Lerp(.15f,8f,strike);
        // Match the head's current world location to the lens target. No player translation.
        Vector3 close=cameraPosition-forward*.32f; close.y=cameraPosition.y-.015f;
        visualRoot.position+=(close-head.position)*strike;
        if(metal && !metalStarted && t>=1.32f){metalStarted=true;metal.Play();}
        float impact=Ease((t-1.7f)/.17f)*(1-Ease((t-2.18f)/.32f));
        flash=allowRedFlash?Mathf.Clamp01(.8f*impact):0;
        Vector3 shake=allowCameraShake?new Vector3(Mathf.Sin(t*113),Mathf.Sin(t*137),Mathf.Cos(t*91))*.045f*impact:Vector3.zero;
        Vector3 camPos=cameraPosition+shake;Vector3 look=head.position+Vector3.up*.08f-camPos;
        playerCamera.transform.SetPositionAndRotation(camPos,look.sqrMagnitude>.001f?Quaternion.LookRotation(look,Vector3.up):cameraRest);
    }
    private void EndScare() {
        running=false;finished=true;flash=0;
        if(voice)voice.Stop();if(metal)metal.Stop();if(eyeLight)eyeLight.enabled=false;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        onGameOver.Invoke();
    }
    private void OnGUI() {
        if(!solid || (!running && !finished))return;
        int depth=GUI.depth; GUI.depth=-10000;Color old=GUI.color;
        if(running && flash>0){GUI.color=new Color(1,0,0,flash);GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),solid);}
        if(finished && builtInGameOver) {
            GUI.color=Color.black;GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),solid);GUI.color=Color.white;
            GUIStyle label=new GUIStyle(GUI.skin.label);label.alignment=TextAnchor.MiddleCenter;label.fontSize=Mathf.Max(28,Screen.height/15);label.fontStyle=FontStyle.Bold;
            GUI.Label(new Rect(0,Screen.height*.34f,Screen.width,Screen.height*.12f),"GAME OVER",label);
            if(GUI.Button(new Rect(Screen.width*.5f-100,Screen.height*.53f,200,52),"Retry")) Retry();
        }
        GUI.color=old;GUI.depth=depth;
    }
    public void Retry(){if(retrying)return;retrying=true;Time.timeScale=1f;SceneManager.LoadScene(SceneManager.GetActiveScene().name);}
    private void OnDestroy(){if(solid)Destroy(solid);if((running || finished) && playerCamera)playerCamera.nearClipPlane=previousNearClip;if(running){Cursor.lockState=previousLock;Cursor.visible=previousVisible;}}
}
