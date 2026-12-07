using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace PlayBarn
{
    public static class BarnPresentationAssets
    {
        [MenuItem("Play Barn/Prepare Voice and Lettering Assets")]
        public static void Prepare()
        {
            PrepareVoiceLibrary();
            PrepareFont();
            AssetDatabase.SaveAssets();
        }

        private static void PrepareVoiceLibrary()
        {
            const string path = "Assets/Resources/BarnArcade/MascotVoices.asset";
            var library = AssetDatabase.LoadAssetAtPath<MascotVoiceLibrary>(path);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<MascotVoiceLibrary>();
                AssetDatabase.CreateAsset(library, path);
            }

            var ids = (Mascot[])Enum.GetValues(typeof(Mascot));
            library.speech = Array.ConvertAll(ids, id => Clip(id, ""));
            const string pip = "Assets/BarnArcade/Mascots/PipSpecial/Audio/";
            library.pipScare = Clip(pip + "sc_pip.ogg");
            library.screams = Array.ConvertAll(ids, id => id == Mascot.Pip ? library.pipScare : Clip(id, "sc_"));
            library.pipMetal = Clip(pip + "sc_pip_metal.ogg");
            EditorUtility.SetDirty(library);
        }

        private static AudioClip Clip(Mascot id, string prefix) =>
            Clip("Assets/BarnArcade/Audio/" + prefix + id.ToString().ToLowerInvariant() + ".ogg");

        private static AudioClip Clip(string file)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(file);
            if (clip == null)
                Debug.LogWarning("Missing supplied mascot audio: " + file);
            return clip;
        }

        private static void PrepareFont()
        {
            const string path = "Assets/Resources/Fonts/MetalMania-SDF.asset";
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Fonts/MetalMania-Regular.ttf");
                font = TMP_FontAsset.CreateFontAsset(source, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024,
                    AtlasPopulationMode.Dynamic, false);
                if (font == null)
                    throw new InvalidOperationException("Could not generate the Metal Mania font atlas.");

                var characters = new System.Text.StringBuilder();
                for (char ch = ' '; ch <= '~'; ch++)
                    characters.Append(ch);
                characters.Append("‘’“”–—…");
                font.TryAddCharacters(characters.ToString(), out string missing);
                if (!string.IsNullOrEmpty(missing))
                    Debug.LogWarning("Metal Mania glyphs absent from the atlas: " + missing);
                if (!font.HasCharacters("BARN ARCADE EXIT SECURITY MILO 0123456789"))
                    throw new InvalidOperationException("Metal Mania lacks required sign glyphs.");

                font.atlasPopulationMode = AtlasPopulationMode.Static;
                font.name = "Metal Mania SDF";
                font.atlasTexture.name = "Metal Mania Atlas";
                font.material.name = "Metal Mania Lettering";
                AssetDatabase.CreateAsset(font, path);
                AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
                AssetDatabase.AddObjectToAsset(font.material, font);
            }

            // Direct TMP settings and world labels to the shipped SDF instead of a fallback font.
            TMP_Settings.defaultFontAsset = font;
            EditorUtility.SetDirty(TMP_Settings.instance);
        }
    }
}
