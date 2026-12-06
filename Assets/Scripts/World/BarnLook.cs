using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PlayBarn
{
    public sealed class BarnLook : MonoBehaviour
    {
        private VolumeProfile profile;

        public void Install()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = BarnArt.Color(0x131615);
            RenderSettings.ambientIntensity = 0.10f;
            Shader.SetGlobalVector("_BarnAmbient", new Vector4(0.011f, 0.014f, 0.012f, 0));
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = BarnArt.Color(0x171b18);
            RenderSettings.fogDensity = 0.018f;

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;

            var color = profile.Add<ColorAdjustments>(true);
            color.saturation.value = -5;
            color.contrast.value = 15;
            color.postExposure.value = -0.10f;

            var vignette = profile.Add<Vignette>(true);
            vignette.color.value = BarnArt.Color(0x13100f);
            vignette.intensity.value = 0.25f;
            vignette.smoothness.value = 0.53f;

            var grain = profile.Add<FilmGrain>(true);
            grain.type.value = FilmGrainLookup.Thin2;
            grain.intensity.value = 0.065f;
            grain.response.value = 0.69f;

            profile.Add<ChromaticAberration>(true).intensity.value = 0.06f;

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = 0.70f;
            bloom.intensity.value = 0.065f;
            bloom.scatter.value = 0.38f;
            bloom.clamp.value = 1.15f;
            profile.Add<Tonemapping>(true).mode.value = TonemappingMode.Neutral;

            gameObject.AddComponent<RetroScreen>().Install();
        }

        private void OnDestroy()
        {
            if (profile != null)
                Destroy(profile);
        }
    }
}
