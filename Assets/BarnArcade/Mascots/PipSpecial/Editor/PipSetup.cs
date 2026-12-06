#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class PipSetup
{
    [MenuItem("Tools/Barn Arcade/Setup Selected Pip Replacement")]
    public static void Setup() {
        GameObject go=Selection.activeGameObject;
        if(!go || EditorUtility.IsPersistent(go)) { Debug.LogError("Select the Pip instance in the scene or prefab mode.");return; }
        MascotParts parts=go.GetComponent<MascotParts>();
        if(!parts)parts=Undo.AddComponent<MascotParts>(go);
        Undo.RecordObject(parts,"Bind Pip joints");
        if(!parts.root)parts.root=go.transform;
        if(!parts.BindParts()){Debug.LogError("Selected object does not contain the new Pip GLB hierarchy.",go);return;}
        if(parts.wheels.Length!=0){Debug.LogError("This is the old wheeled Pip, not the replacement.",go);return;}
        PipSpecialJumpscare.TuneWalk(parts);
        var scare=go.GetComponent<PipSpecialJumpscare>();if(!scare)scare=Undo.AddComponent<PipSpecialJumpscare>(go);
        Undo.RecordObject(scare,"Setup Pip scare");scare.parts=parts;
        string dir="Assets/BarnArcade/Mascots/PipSpecial/Audio/";
        scare.sc_pip=AssetDatabase.LoadAssetAtPath<AudioClip>(dir+"sc_pip.ogg");scare.metalBreak=AssetDatabase.LoadAssetAtPath<AudioClip>(dir+"sc_pip_metal.ogg");
        EditorUtility.SetDirty(parts);EditorUtility.SetDirty(scare);
        PrefabUtility.RecordPrefabInstancePropertyModifications(parts);PrefabUtility.RecordPrefabInstancePropertyModifications(scare);
        Debug.Log("Pip bound. Assign player controls and the existing Pip-only capture event to Play().",go);
    }
    [MenuItem("Tools/Barn Arcade/Test Selected Pip Scare (Play Mode)")]
    public static void Test() {
        if(!EditorApplication.isPlaying){Debug.LogError("Enter Play mode first.");return;}
        var go=Selection.activeGameObject;var s=go?go.GetComponentInParent<PipSpecialJumpscare>():null;
        if(!s){Debug.LogError("Select Pip root with PipSpecialJumpscare.");return;}s.Play();
    }
}
#endif
