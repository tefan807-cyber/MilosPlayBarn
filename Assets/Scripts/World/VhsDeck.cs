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
        private Vector3 screenCenter;
        private Transform scrubBar;
        private ReelFootage footage;
        internal OfficeReel Reel { get; private set; }

        internal bool Reviewing => Reel != null && Reel.Inserted && !Reel.Ready && Focused(game.Player);
        internal Vector3 ScreenCenter => transform.TransformPoint(screenCenter);

        internal void PlaceForSecurity(Building world, Vector3 position, float yaw)
        {
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            transform.localScale = Vector3.one * 1.45f;
            Transform stand = BarnArt.Node("Security monitor stand", world.Root, position, yaw);
            world.Art.Box("Monitor shelf", stand, new Vector3(0, -0.04f, 0),
                new Vector3(1.05f, 0.08f, 0.72f), world.Art.Wood);
            world.Art.Box("Monitor shelf support", stand, new Vector3(0, -0.57f, 0),
                new Vector3(0.55f, 1.06f, 0.62f), world.Art.Trim);
            display.transform.localPosition = new Vector3(0, 0.595f, -0.257f);
        }

        internal void SetSecurityFeed(Material feed)
        {
            image.GetComponent<Renderer>().sharedMaterial = feed;
            image.gameObject.SetActive(true);
        }

        internal void ShowSecurityChannel(string label, bool powered)
        {
            image.gameObject.SetActive(powered);
            SetCaption(label);
        }

        public override string Prompt
        {
            get
            {
                if (Reel == null)
                    return Words.Get(watched ? "tape.logged" :
                        started ? "tape.playing" : CanPlay() ? "tape.insert" : "tape.no_media");
                if (!Reel.Inserted)
                    return Words.Get(game.Objectives.Complete ? "reel.insert" : "reel.need_evidence");
                return Words.Get(Reel.Ready ? "reel.complete" : Reel.Playing ? "reel.pause" : "reel.play");
            }
        }

        public override string AlternatePrompt => Reel != null && Reel.CanPin ? Words.Get("reel.pin") : string.Empty;

        private bool CanPlay() => game.Objectives.Has(Evidence.Tape) || game.Save.TapeUnlocked(game.EvidenceSlot);

        public override void Use(FirstPerson player)
        {
            if (Reel != null)
            {
                bool wasInserted = Reel.Inserted;
                Reel.Use();
                if (!wasInserted && Reel.Inserted)
                {
                    image.gameObject.SetActive(true);
                    scrubBar.parent.gameObject.SetActive(true);
                    if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                        footage = new ReelFootage(game.World.Art, game.World.Root, image.GetComponent<Renderer>());
                    game.Audio.Play("static", transform.position, 0.58f);
                    game.Noise.Emit(transform.position, 7.8f);
                    if (Reel.Ready)
                        game.ReelFiled();
                    else
                        game.BeginReelReview();
                    UpdateReel(0);
                }
                return;
            }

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

        public override void Alternate(FirstPerson player)
        {
            if (!Reviewing)
                return;
            if (Reel.Pin())
            {
                game.Audio.Play("switch", transform.position, 0.44f);
                UpdateReel(0);
            }
        }

        internal bool HandleStrafe(float seconds)
        {
            if (!Reviewing)
                return false;

            float direction = (game.Controls.Held(WatchAction.Right) ? 1 : 0) -
                              (game.Controls.Held(WatchAction.Left) ? 1 : 0);
            Reel.Scrub(direction, seconds);
            return true;
        }

        private bool Focused(FirstPerson player)
        {
            if (player.IsHidden)
                return false;
            Vector3 offset = ScreenCenter - player.Eyes;
            if (offset.sqrMagnitude > 6.25f || Vector3.Dot(offset.normalized, player.View.transform.forward) < 0.78f)
                return false;
            return !Physics.Linecast(player.Eyes, ScreenCenter, out RaycastHit hit, BarnLayers.Occlusion,
                QueryTriggerInteraction.Ignore) || hit.collider.GetComponentInParent<VhsDeck>() == this;
        }

        internal void UpdateReel(float seconds)
        {
            if (!Reel.Inserted)
                return;
            bool focused = game.IsPlaying && Focused(game.Player);
            bool rolling = focused && Reel.Playing;
            if (rolling)
            {
                Reel.Advance(seconds);
                if (Reel.Playing && !motor.isPlaying)
                    BarnAudio.PlayConfigured(motor);
                if (Time.time >= noiseAt)
                {
                    noiseAt = Time.time + 2f;
                    game.Noise.Emit(transform.position, 5.7f);
                }
            }
            else if (motor.isPlaying)
                motor.Stop();

            footage?.Display(Reel.Position, Reel.Ready);
            float length = 0.48f * (Reel.Ready ? 1 : Reel.Position / ReelAnomalies.TapeEnds);
            scrubBar.localScale = new Vector3(Mathf.Max(0.001f, length), 0.006f, 0.005f);
            scrubBar.localPosition = new Vector3(-0.24f + length / 2, 0, -0.003f);
            string status = Reel.Ready ? Words.Get("reel.arcade_label") :
                Words.Format(Reel.Playing ? "reel.time_play" : "reel.time_stop", ReelAnomalies.Clock(Reel.Position));
            SetCaption(status);
        }

        private void OnDestroy() => footage?.Dispose();

        private void Update()
        {
            if (Reel != null)
            {
                UpdateReel(Time.deltaTime);
                return;
            }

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
            deck.screenCenter = face + new Vector3(0, 0.03f, -0.019f);
            if (building.Game.IsBarnArcade)
                deck.image = art.Box("Archive image", root, face + new Vector3(0, 0.025f, -0.015f),
                    new Vector3(0.497f, 0.335f, 0.009f), art.Archive);
            else
            {
                deck.Reel = new OfficeReel(building.Game);
                deck.image = art.Shape("CRT reel feed", root, PrimitiveType.Quad, deck.screenCenter,
                    new Vector3(0.497f, 0.335f, 1), art.Archive);
                Transform track = art.Box("Tape timeline", root, new Vector3(0, 0.244f, -0.254f),
                    new Vector3(0.48f, 0.006f, 0.005f), art.Charcoal);
                // Use an unscaled parent so the progress fill stays in monitor dimensions.
                Transform timeline = BarnArt.Node("Tape progress", root, track.localPosition);
                track.SetParent(timeline, false);
                track.localPosition = Vector3.zero;
                deck.scrubBar = art.Box("Tape progress fill", timeline, Vector3.zero,
                    new Vector3(0.001f, 0.006f, 0.005f), art.Mint);
                timeline.gameObject.SetActive(false);
            }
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
