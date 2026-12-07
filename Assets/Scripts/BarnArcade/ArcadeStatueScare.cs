using System;
using UnityEngine;

namespace PlayBarn
{
    internal sealed class ArcadeStatueScare : IDisposable
    {
        private const float RevealAt = 1.76f;
        private const float Duration = 3.52f;
        private readonly BarnGame game;
        private readonly MascotVoice voice;
        private readonly Transform stage;
        private readonly Transform figure;
        private readonly ArcadeStatueModel model;
        private readonly Light lamp;
        private readonly float started = Time.unscaledTime;
        private bool played;
        internal float Progress { get; private set; }

        internal ArcadeStatueScare(BarnGame game, ArcadeStatue attacker)
        {
            this.game = game;
            voice = attacker.Voice;
            game.Audio.StopEffects();
            AudioListener.pause = true;
            game.ScareFade = 1;
            stage = BarnArt.Node("Arcade capture insert", game.transform, new Vector3(11, 17, 6));
            figure = BarnArt.Node(attacker.Kind.ToString(), stage, Vector3.forward * 2.8f, 180);
            model = new ArcadeStatueModel(game.World.Art, figure, attacker.Kind);
            voice.MountForScare(model.Face);
            Transform camera = game.Player.View.transform;
            camera.SetPositionAndRotation(new Vector3(stage.position.x, model.Face.position.y - 0.12f, stage.position.z),
                Quaternion.identity);
            game.Player.View.backgroundColor = Color.black;
            game.World.Art.Box("Dark insert", stage, new Vector3(0, 2, 4.1f), new Vector3(17, 10, 0.15f),
                game.World.Art.Charcoal);
            lamp = BarnArt.Node("Capture light", stage, new Vector3(-0.38f, model.Face.position.y - stage.position.y + 0.31f, 0.16f)).gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.shadows = LightShadows.None;
            lamp.range = 4f;
            lamp.intensity = 0;
            lamp.color = BarnArt.Color(0xc99265);
        }

        internal bool Tick(float now)
        {
            float elapsed = now - started;
            if (!played && elapsed >= ScareSequence.SilentLead)
            {
                played = true;
                voice.PlayScareCue();
            }
            if (elapsed < RevealAt)
                return false;

            Progress = Mathf.Clamp01((elapsed - RevealAt) / (Duration - RevealAt));
            float advance = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.20f, 0.57f, Progress));
            figure.localPosition = Vector3.forward * Mathf.Lerp(2.8f, 0.72f, advance);
            model.Animate(0, 0, Mathf.Lerp(19, 0, advance), advance);
            lamp.intensity = Mathf.Lerp(1.5f, 5f, advance);
            game.ScareFade = Mathf.Clamp01(1 - Progress * 11) + Mathf.InverseLerp(0.78f, 1, Progress);
            return elapsed >= Duration;
        }

        public void Dispose() => UnityEngine.Object.Destroy(stage.gameObject);
    }
}
