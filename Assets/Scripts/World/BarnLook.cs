using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PlayBarn
{
    public sealed class BarnLook : MonoBehaviour
    {
        private VolumeProfile profile;
        private ColorAdjustments color;
        private Vignette vignette;
        private FilmGrain grain;
        private Bloom bloom;
        private ShadowsMidtonesHighlights split;
        private bool arcade;

        public void Install()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.ambientIntensity = 0f;
            Shader.SetGlobalVector("_BarnAmbient", Vector4.zero);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = BarnArt.Color(0x171b18);
            RenderSettings.fogDensity = 0.018f;

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;

            color = profile.Add<ColorAdjustments>(true);
            color.colorFilter.value = BarnArt.Color(0xffefd9);
            color.saturation.value = -5;
            color.contrast.value = 15;
            color.postExposure.value = -0.10f;

            vignette = profile.Add<Vignette>(true);
            vignette.color.value = BarnArt.Color(0x13100f);
            vignette.intensity.value = 0.25f;
            vignette.smoothness.value = 0.53f;

            grain = profile.Add<FilmGrain>(true);
            grain.type.value = FilmGrainLookup.Thin2;
            grain.intensity.value = 0.065f;
            grain.response.value = 0.69f;

            profile.Add<ChromaticAberration>(true).intensity.value = 0.06f;

            bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = 0.70f;
            bloom.intensity.value = 0.065f;
            bloom.scatter.value = 0.38f;
            bloom.clamp.value = 1.15f;
            profile.Add<Tonemapping>(true).mode.value = TonemappingMode.Neutral;

            split = profile.Add<ShadowsMidtonesHighlights>(true);
            split.active = false;
            split.shadows.value = new Vector4(0.88f, 1.04f, 0.93f, 0);
            split.shadowsStart.value = 0;
            split.shadowsEnd.value = 0.38f;
            gameObject.AddComponent<RetroScreen>().Install();
        }

        internal void SetArcadeStyle(bool enabled)
        {
            if (arcade == enabled)
                return;
            arcade = enabled;
            color.colorFilter.value = enabled ? BarnArt.Color(0xffe8ce) : BarnArt.Color(0xffefd9);
            color.postExposure.value = enabled ? -0.22f : -0.10f;
            vignette.intensity.value = enabled ? 0.28f : 0.25f;
            vignette.smoothness.value = enabled ? 0.57f : 0.53f;
            grain.intensity.value = enabled ? 0.08f : 0.065f;
            bloom.intensity.value = enabled ? 0.035f : 0.065f;
            split.active = enabled;
        }

        private void OnDestroy()
        {
            if (profile != null)
                Destroy(profile);
        }
    }
}
