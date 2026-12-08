using System;
using UnityEngine;

namespace PlayBarn
{
    internal sealed class ArcadeStatueScare : IDisposable
    {
        private readonly BarnGame game;
        private readonly ArcadeStatueKind kind;
        private readonly Transform stage;
        private readonly Transform figure;
        private readonly Transform camera;
        private readonly ArcadeActorRig model;
        private readonly ArcadeStatueModel fallback;
        private readonly AudioSource foley;
        private readonly Light lamp;
        private readonly Vector3 cameraStart;
        private readonly float duration, blackout;
        private readonly ArcadeThreatSettings tuning;
        private readonly float started = Time.unscaledTime;
        private bool leadPlayed, impactPlayed;
        internal float Progress { get; private set; }

        internal ArcadeStatueScare(BarnGame game, ArcadeStatue attacker)
        {
            this.game = game;
            kind = attacker.Kind;
            tuning = attacker.Tuning;
            duration = attacker.ScareSeconds;
            blackout = attacker.SwitchBlackoutSeconds;
            game.Audio.StopEffects();
            stage = BarnArt.Node("Arcade capture insert", game.transform, new Vector3(11, 17, 6));
            figure = BarnArt.Node(kind.ToString(), stage, Vector3.forward * 2.35f, 180);
            model = ArcadeActorRig.Place(figure, kind);
            if (!model.CanScare)
            {
                Debug.LogWarning(kind + " capture pose unavailable. Using the existing arcade scare.");
                model.Show(false, BarnLayers.Mascot);
                fallback = new ArcadeStatueModel(game.World.Art, figure, kind);
            }
            camera = game.Player.View.transform;
            float face = (fallback?.Face ?? model.Face).position.y;
            cameraStart = new Vector3(stage.position.x, face - 0.14f, stage.position.z);
            camera.SetPositionAndRotation(cameraStart, Quaternion.identity);
            game.Player.View.backgroundColor = Color.black;
            game.World.Art.Box("Dark insert", stage, new Vector3(0, 2, 4.5f), new Vector3(17, 10, 0.15f),
                game.World.Art.Charcoal);
            lamp = BarnArt.Node("Capture light", stage, new Vector3(-0.38f, face - stage.position.y, 0.24f)).gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.shadows = LightShadows.None;
            lamp.range = 5f;
            lamp.color = kind == ArcadeStatueKind.Claw ? BarnArt.Color(0xc99265) : BarnArt.Color(0x9ac8db);
            foley = BarnAudio.CreateSource("Arcade scare foley", stage, cameraStart, false);
            foley.ignoreListenerPause = true;
        }

        internal bool Tick(float now)
        {
            float elapsed = now - started;
            Progress = Mathf.Clamp01(elapsed / duration);
            if (!leadPlayed && kind == ArcadeStatueKind.Claw)
            {
                leadPlayed = true;
                PlayFoley("claw_hiss");
            }
            float impactTime = kind == ArcadeStatueKind.Claw ? duration * 0.33f : tuning.switchLeverHitSeconds;
            if (!impactPlayed && elapsed >= impactTime)
            {
                impactPlayed = true;
                PlayFoley(kind == ArcadeStatueKind.Claw ? "claw_snap" : "switch_slam");
            }

            if (fallback != null)
            {
                float advance = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.20f, 0.57f, Progress));
                figure.localPosition = Vector3.forward * Mathf.Lerp(2.8f, 0.72f, advance);
                fallback.Animate(0, 0, 0, advance);
                lamp.intensity = 4.5f;
                game.ScareFade = Mathf.Clamp01(1 - Progress * 11);
                return elapsed >= duration;
            }

            if (kind == ArcadeStatueKind.Claw)
            {
                float thrust = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.03f, 0.33f, Progress));
                figure.localPosition = Vector3.forward * Mathf.Lerp(2.35f, 1.14f, thrust);
                float lift = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.40f, 0.90f, Progress));
                model.Attack(Progress, cameraStart + Vector3.forward * 0.25f);
                camera.SetPositionAndRotation(cameraStart + new Vector3(tuning.cameraSideMetres, tuning.cameraLiftMetres, 0.31f) * lift,
                    Quaternion.Euler(14f * lift, -13f * lift, -23f * lift));
                lamp.intensity = 5.2f;
                game.ScareFade = 0;
            }
            else
            {
                float leverHitSeconds = tuning.switchLeverHitSeconds;
                bool black = elapsed >= leverHitSeconds && elapsed < leverHitSeconds + blackout;
                float reveal = elapsed >= leverHitSeconds + blackout ? 1 : 0;
                figure.localPosition = Vector3.forward * Mathf.Lerp(2.35f, 0.58f, reveal);
                model.Attack(Mathf.Lerp(Mathf.Min(Progress, 0.27f), 0.73f, reveal), cameraStart);
                lamp.intensity = Mathf.Repeat(elapsed * 14f, 1) < 0.32f ? 1.25f : 5.4f;
                game.ScareFade = black ? 1 : 0;
            }
            return elapsed >= duration;
        }

        private void PlayFoley(string name)
        {
            AudioClip clip = ArcadeVoiceDirector.Clip(name);
            if (clip != null)
                foley.PlayOneShot(clip, 0.52f * game.Save.settings.effects);
        }

        public void Dispose() => UnityEngine.Object.Destroy(stage.gameObject);
    }
}
