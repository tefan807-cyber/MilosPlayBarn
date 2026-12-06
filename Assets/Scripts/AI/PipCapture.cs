using System;
using UnityEngine;

namespace PlayBarn
{
    internal static class PipCapture
    {
        internal static PipSpecialJumpscare Begin(BarnGame game, Animatronic attacker)
        {
            var stage = BarnArt.Node("Pip scare insert", game.World.Root, new Vector3(9.8f, 16, 6.16f));
            var figure = BarnArt.Node("Pip approach", stage, Vector3.forward * 3.3f, 180);
            var model = new ArticulatedMascot(figure, Mascot.Pip);
            Camera camera = game.Player.View;
            camera.transform.SetPositionAndRotation(stage.position + Vector3.up * 1.13f, Quaternion.identity);
            camera.backgroundColor = Color.black;

            AddLight(stage, new Vector3(-0.7f, 1.55f, 0.8f), BarnArt.Color(0xcfab91), 0.84f, 4.5f);
            AddLight(stage, new Vector3(0.6f, 1.2f, 3.2f), BarnArt.Color(0x90b8a9), 1.1f, 3.2f);

            var clipLibrary = Resources.Load<MascotVoiceLibrary>("BarnArcade/MascotVoices");
            var scare = model.Parts.gameObject.AddComponent<PipSpecialJumpscare>();
            scare.parts = model.Parts;
            scare.playerCamera = camera;
            scare.disableDuringScare = new Behaviour[] { game.Player, attacker };
            scare.sc_pip = BarnAudio.CheckClip(clipLibrary?.pipScare, "PipSpecial/Audio/sc_pip");
            scare.metalBreak = BarnAudio.CheckClip(clipLibrary?.pipMetal, "PipSpecial/Audio/sc_pip_metal");
            scare.volume *= game.Save.settings.effects;
            scare.builtInGameOver = false;
            scare.onGameOver.AddListener(game.FinishCapture);
            var agent = attacker.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent.isOnNavMesh)
                agent.isStopped = true;
            attacker.Rig.SetModelVisible(false);
            if (!scare.TryPlay(camera))
                throw new InvalidOperationException("Pip's imported scare rig could not start.");
            return scare;
        }

        private static void AddLight(Transform parent, Vector3 position, Color color, float intensity, float range)
        {
            var light = BarnArt.Node("Pip stage lamp", parent, position).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }
    }
}
