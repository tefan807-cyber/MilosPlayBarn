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
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = BarnArt.Color(0x222722);
            RenderSettings.fogDensity = 0.027f;

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;

            var color = profile.Add<ColorAdjustments>(true);
            color.saturation.value = -23;
            color.contrast.value = 13;
            color.postExposure.value = 0.12f;

            var vignette = profile.Add<Vignette>(true);
            vignette.color.value = BarnArt.Color(0x13100f);
            vignette.intensity.value = 0.49f;
            vignette.smoothness.value = 0.53f;

            var grain = profile.Add<FilmGrain>(true);
            grain.type.value = FilmGrainLookup.Thin2;
            grain.intensity.value = 0.10f;
            grain.response.value = 0.69f;

            profile.Add<ChromaticAberration>(true).intensity.value = 0.06f;

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = 0.83f;
            bloom.intensity.value = 0.18f;
            bloom.scatter.value = 0.57f;

            gameObject.AddComponent<RetroScreen>().Install();
        }

        private void OnDestroy()
        {
            if (profile != null)
                Destroy(profile);
        }
    }
}
