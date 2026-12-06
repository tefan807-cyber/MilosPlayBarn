using TMPro;
using UnityEngine;

namespace PlayBarn
{
    public sealed class VhsDeck : Interactable
    {
        private const float Runtime = 16f;
        private BarnGame game;
        private AudioSource motor;
        private Transform image;
        private TextMeshPro display;
        private float progress;
        private bool started;
        private bool watched;
        private float noiseAt;

        public override string Prompt => Words.Get(watched ? "tape.logged" :
            started ? "tape.playing" : CanPlay() ? "tape.insert" : "tape.no_media");

        private bool CanPlay() => game.Objectives.Has(Evidence.Tape) || game.Save.TapeUnlocked(game.EvidenceSlot);

        public override void Use(FirstPerson player)
        {
            if (started || watched)
                return;
            if (!CanPlay())
            {
                game.Say("tape.no_media", 2f);
                return;
            }

            started = true;
            game.Audio.Play("static", transform.position, 0.58f);
            BarnAudio.PlayConfigured(motor);
            image.gameObject.SetActive(true);
            game.Noise.Emit(transform.position, 7.8f);
        }

        private void Update()
        {
            if (!started || watched || !game.IsPlaying)
                return;

            if (Time.time >= noiseAt)
            {
                noiseAt = Time.time + 2f;
                game.Noise.Emit(transform.position, 5.7f);
            }

            Vector3 direction = transform.position - game.Player.Eyes;
            if (direction.sqrMagnitude > 17f || Vector3.Dot(direction.normalized, game.Player.View.transform.forward) < 0.21f)
            {
                SetCaption(Words.Get("tape.tracking"));
                return;
            }

            progress += Time.deltaTime;
            int segment = Mathf.Min(2, Mathf.FloorToInt(progress / (Runtime / 3f)));
            SetCaption(Words.Get("archive.1." + segment));
            if (progress >= Runtime)
            {
                watched = true;
                game.Save.WatchTape(game.EvidenceSlot);
                game.Store();
                motor.Stop();
                image.gameObject.SetActive(false);
                SetCaption(Words.Get("tape.finished"));
                game.Say("tape.logged", 3.5f);
            }
        }

        private void SetCaption(string value)
        {
            if (display.text == value)
                return;
            display.text = value;
            BarnArt.FitText(display, 0.058f, 0.46f);
        }

        public void Refresh() => motor.volume = game.Save.settings.effects * 0.27f;

        public static VhsDeck Place(Building building, Transform parent, Vector3 at)
        {
            BarnArt art = building.Art;
            Transform root = BarnArt.Node("Tape player and monitor", parent, at);
            Vector3 face = new Vector3(0, 0.39f, -0.23f);
            art.Box("VHS recorder", root, new Vector3(0, 0.057f, 0),
                new Vector3(0.59f, 0.115f, 0.43f), art.Trim, true);
            art.Box("VHS slot", root, new Vector3(-0.056f, 0.069f, -0.222f),
                new Vector3(0.35f, 0.044f, 0.015f), art.Charcoal);
            art.Box("TV casing", root, new Vector3(0, 0.39f, 0),
                new Vector3(0.65f, 0.535f, 0.46f), art.Trim, true);
            art.Box("CRT glass", root, face, new Vector3(0.535f, 0.416f, 0.022f), art.Charcoal);

            var deck = root.gameObject.AddComponent<VhsDeck>();
            deck.game = building.Game;
            deck.image = art.Box("Archive image", root, face + new Vector3(0, 0.025f, -0.015f),
                new Vector3(0.497f, 0.335f, 0.009f), art.Archive);
            deck.display = art.Type(root, "tape.deck", new Vector3(0, 0.204f, -0.257f), 0, 0.058f,
                BarnArt.Color(0xaabf9b), 0.46f);
            deck.image.gameObject.SetActive(false);
            deck.motor = BarnAudio.CreateSource("VHS transport", root, root.position, true);
            building.Game.Audio.Configure(deck.motor, "roomtone", 0.27f, true, false);
            deck.motor.maxDistance = 12;
            return deck;
        }
    }
}
