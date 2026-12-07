using UnityEngine;

namespace PlayBarn
{
    public sealed class BarnUI : MonoBehaviour
    {
        private enum Page { None, Settings, Testimony, Credits, Controls }

        private static readonly Color Ivory = BarnArt.Color(0xeadcc5);
        private static readonly Color Brass = BarnArt.Color(0xd1a572);
        private static readonly Color Dim = BarnArt.Color(0xa3a397);
        private static readonly Color Ink = BarnArt.Color(0x191d19);
        private static readonly Color Green = BarnArt.Color(0xa5bc9d);
        private static readonly Color Alarm = BarnArt.Color(0xc07663);

        private BarnGame game;
        private BarnArt art;
        private Page page;
        private bool clipboard;
        private WatchAction? listeningForKey;
        private string controlsStatus;
        private ControlBindings Keys => game.Controls;
        private GUIStyle headline;
        private GUIStyle display;
        private GUIStyle mono;
        private GUIStyle center;
        private GUIStyle paragraph;
        private GUIStyle right;
        private GUIStyle emptyButton;
        private GUIStyle slider;
        private GUIStyle sliderHandle;
        private Texture2D leftShade;
        private Texture2D lowerShade;
        private float width;
        private float height;
        private float arcadeCardUntil;

        public bool SubpageOpen => page != Page.None;

        public void Install(BarnGame owner, BarnArt assets)
        {
            game = owner;
            art = assets;
            leftShade = Gradient(false);
            lowerShade = Gradient(true);
        }

        public void ToggleClipboard() => clipboard = !clipboard;

        internal void SetClipboard(bool open) => clipboard = open;
        internal void ShowArcadeCard() => arcadeCardUntil = Time.unscaledTime + 3.2f;

        public void ResetPages()
        {
            page = Page.None;
            clipboard = false;
            arcadeCardUntil = 0;
            listeningForKey = null;
            controlsStatus = null;
        }

        public bool GoBack()
        {
            if (listeningForKey.HasValue)
            {
                listeningForKey = null;
                controlsStatus = null;
                return true;
            }
            if (page == Page.None)
                return false;
            page = Page.None;
            return true;
        }

        private static Texture2D Gradient(bool vertical)
        {
            const int length = 96;
            var texture = new Texture2D(vertical ? 1 : length, vertical ? length : 1,
                TextureFormat.RGBA32, false, false) { wrapMode = TextureWrapMode.Clamp };
            for (int index = 0; index < length; index++)
            {
                float t = index / (length - 1f);
                float alpha = vertical ? Mathf.Pow(1 - t, 1.5f) : Mathf.Pow(1 - t, 1.75f);
                texture.SetPixel(vertical ? 0 : index, vertical ? index : 0,
                    new Color(0.019f, 0.025f, 0.019f, alpha * 0.96f));
            }
            texture.Apply(false, true);
            return texture;
        }

        private void InitializeStyles()
        {
            headline = Style(Resources.Load<Font>("Fonts/MetalMania-Regular"), 103, TextAnchor.MiddleLeft);
            display = Style(art.Display, 62, TextAnchor.MiddleLeft);
            mono = Style(art.Mono, 16, TextAnchor.MiddleLeft);
            center = Style(art.Mono, 16, TextAnchor.MiddleCenter);
            paragraph = Style(art.Mono, 17, TextAnchor.UpperLeft);
            paragraph.wordWrap = true;
            right = Style(art.Mono, 16, TextAnchor.MiddleRight);
            emptyButton = new GUIStyle();

            slider = new GUIStyle
            {
                fixedHeight = 4,
                normal = { background = Texture2D.whiteTexture }
            };
            sliderHandle = new GUIStyle
            {
                fixedWidth = 12,
                fixedHeight = 18,
                normal = { background = Texture2D.whiteTexture }
            };
        }

        private static GUIStyle Style(Font font, int size, TextAnchor alignment) => new GUIStyle
        {
            font = font,
            fontSize = size,
            alignment = alignment,
            richText = false
        };

        private void OnGUI()
        {
            if (headline == null)
                InitializeStyles();

            Matrix4x4 oldMatrix = GUI.matrix;
            Color oldColor = GUI.color;
            int oldDepth = GUI.depth;
            float scale = Mathf.Min(Screen.width / 1440f, Screen.height / 900f);
            width = Screen.width / scale;
            height = Screen.height / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            GUI.depth = 1;
            GUI.color = Color.white;

            if (page != Page.None)
                DrawPage();
            else
            {
                switch (game.Mode)
                {
                    case GameMode.Title:
                        Title();
                        break;
                    case GameMode.Playing:
                        if (game.Office != null)
                            OfficeHud(game.Office);
                        else
                            Hud();
                        break;
                    case GameMode.Paused:
                        PauseCard();
                        break;
                    case GameMode.Caught:
                        Scare();
                        break;
                    case GameMode.Dead:
                        Fill(new Rect(0, 0, width, height), Color.black);
                        Report("report.dead", "report.dead.label", "report.dead.note", Alarm);
                        break;
                    case GameMode.ShiftClear:
                        Report("report.clear", "report.clear.label", null, Green);
                        break;
                    case GameMode.ShiftEnded:
                        Report("report.ended", "report.ended.label", game.Office == null ? "report.ended.note" : null, Brass);
                        break;
                }
            }

            if (game.TestMode)
            {
                var badge = new Rect(width - 170, 13, 151, 29);
                Fill(badge, WithAlpha(Ink, 0.94f));
                Fill(new Rect(badge.x, badge.y, 2, badge.height), Brass);
                Copy(badge.x + 12, badge.y, badge.width - 18, badge.height, "office.test_mode", mono, Brass, 15);
            }

            GUI.depth = oldDepth;
            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
        }

        private void Title()
        {
            Texture(new Rect(0, 0, width * 0.79f, height), leftShade, Color.white);
            Texture(new Rect(0, height - 205, width, 205), lowerShade, Color.white);
            float x = width * 0.065f;
            float y = height * 0.15f;
            Copy(x + 4, y, 500, 27, "title.eyebrow", mono, Brass);
            float flicker = Mathf.Lerp(0.78f, 1f, Mathf.PerlinNoise(14.3f, Time.unscaledTime * 2.1f));
            Color litTitle = WithAlpha(Ivory, flicker);
            Type(new Rect(x - 4, y + 40, 725, 124), Words.Get("title.first"), headline, litTitle);
            Type(new Rect(x - 4, y + 144, 725, 124), Words.Get("title.second"), headline, litTitle);
            Fill(new Rect(x + 4, y + 278, 396, 1), WithAlpha(Ivory, 0.29f));

            if (Button(new Rect(x + 4, y + 316, 305, 58), Words.Get("menu.start"), true))
                game.PlayFromTitle(false);
            if (Button(new Rect(x + 4, y + 386, 305, 47), Words.Get("menu.controls")))
                page = Page.Controls;
            if (Button(new Rect(x + 4, y + 441, 305, 47), Words.Get("menu.settings")))
                page = Page.Settings;
            if (Button(new Rect(x + 4, y + 496, 305, 47), Words.Get("menu.quit")))
                game.Quit();

            Copy(x + 4, height - 68, 475, 31, "title.location", mono, Dim);
            if (game.Save.ArcadeReelUnlocked)
            {
                if (Button(new Rect(width - 322, height - 85, 257, 43), Words.Get("arcade.start")))
                    game.PlayFromTitle(true);
            }
            else
                Copy(width - 409, height - 71, 344, 26, "reel.arcade_locked", right, Dim);
            if (game.Save.ArcadeTestimoniesFiled &&
                Button(new Rect(width - 322, height - 140, 257, 43), Words.Get("office.start")))
                game.StartOffice();
            Marks(new Rect(35, 30, width - 70, height - 60), 16, WithAlpha(Ivory, 0.27f));
        }

        private void OfficeHud(OfficeShift night)
        {
            Copy(43, 35, 400, 28, "office.hud", mono, Ivory);
            Type(new Rect(43, 67, 400, 25), Words.Format("office.clock", night.Hour), mono, Brass);
            Color power = night.Power < 18 ? Alarm : Green;
            Type(new Rect(43, 96, 400, 24), Words.Format("office.power", night.Power), mono, power);
            Fill(new Rect(43, 123, 141, 3), WithAlpha(power, 0.30f));
            Fill(new Rect(43, 123, 141 * night.Power / 100f, 3), power);
            string door = !night.Powered ? "office.door_failed" : night.DoorClosed ? "office.door_closed" : "office.door_open";
            if (night.Powered)
            {
                if (Button(new Rect(width - 292, height - 188, 252, 45),
                    Words.Format(door, Keys.Label(WatchAction.Use)), night.DoorClosed))
                    night.ToggleDoor();
            }
            else
                Copy(width - 340, height - 181, 300, 32, door, mono, Alarm, 15);

            Type(new Rect(43, 145, 390, 24), Words.Format("phone.seated_replay", Keys.Label(WatchAction.Clipboard)),
                mono, Dim, 14);

            if (night.Powered && Button(new Rect(width - 292, height - 240, 252, 45),
                (night.Patrols.VentOccupied ? "VENT RATTLING — PURGE " : "VENT PURGE ") + Keys.Label(WatchAction.Brace)))
                night.Patrols.PurgeVent();
            {
                var guide = new Rect(width - 361, 36, 321, 161);
                Fill(guide, WithAlpha(Ink, 0.89f));
                Copy(guide.x + 15, guide.y + 8, 292, 20, "office.guide.cameras", mono, Ivory, 14);
                Copy(guide.x + 15, guide.y + 29, 292, 20, "office.guide.battery", mono, Ivory, 14);
                Copy(guide.x + 15, guide.y + 50, 292, 20, "office.guide.door", mono, Ivory, 14);
                Type(new Rect(guide.x + 15, guide.y + 73, 300, 36), "Watch the aisle to freeze Pip. Purge Barnaby’s vent.", paragraph, Ivory, 14);
                Copy(guide.x + 15, guide.y + 119, 292, 31, "office.guide.objective", mono, Green, 14);
            }

            float panelWidth = 970;
            var panel = new Rect((width - panelWidth) / 2, height - 126, panelWidth, 52);
            Fill(panel, WithAlpha(Ink, 0.94f));
            for (int i = 0; i < OfficeCameras.Count; i++)
            {
                float left = panel.x + 17 + i * 188;
                bool selected = night.Powered && night.Cameras.Channel == i;
                if (selected)
                    Fill(new Rect(left, panel.y + 3, 178, 2), Green);
                Type(new Rect(left, panel.y + 7, 180, 21), Words.Format("office.channel", i + 1, OfficeCameras.Label(i)),
                    mono, selected ? Ivory : Dim, 14);
            }
            string controls = night.Powered
                ? Words.Format("office.controls", Keys.Label(WatchAction.Video), Keys.Label(WatchAction.Torch))
                : Words.Get("office.offline");
            Type(new Rect(panel.x + 17, panel.y + 29, 936, 18), controls, mono, night.Powered ? Dim : Alarm, 13);

            Camcorder video = game.Player.Video;
            if (video.On || night.Captured)
            {
                var track = new Rect(width / 2 - 128, height - 184, 256, 34);
                Fill(track, WithAlpha(Ink, 0.94f));
                string state = night.Captured ? "office.saved" : video.Recording ? "office.recording" : "office.record_ready";
                Copy(track.x + 11, track.y + 1, track.width - 22, 26, state, mono, night.Captured ? Green : Alarm, 14);
                if (video.Recording)
                    Fill(new Rect(track.x + 11, track.yMax - 6, (track.width - 22) * video.Progress, 2), Alarm);
            }
            PhoneCaption(height - 70);
        }

        private void Hud()
        {
            float x = 43;
            Type(new Rect(x, 35, 370, 29), game.IsBarnArcade ? Words.Get("arcade.hud") : Words.Format("hud.shift", game.Night), mono, Ivory);
            string inventory = game.IsAnnex
                ? Words.Format("testimony.video", game.RecordedFootage)
                : Words.Format("hud.inventory", game.Objectives.Count, ObjectiveTracker.Total);
            Type(new Rect(x, 62, 370, 22), inventory, mono, Brass);
            OfficePhone phone = game.World.Phone;
            if (phone != null && phone.Ringing && (phone.transform.position - game.Player.Eyes).sqrMagnitude < 100f)
                Copy(x, 87, 320, 23, "phone.ringing", mono, Brass, 14);
            if (game.Player.Video.On)
                VideoHud(game.Player.Video);
            if (clipboard)
                Clipboard(new Rect(width - 454, 65, 408, 505));
            else if (game.World.Deck.Reviewing)
                ReelTransport(game.World.Deck.Reel);

            float y = height - 67;
            Type(new Rect(x, y, 330, 24), Words.Format("hud.clipboard", Keys.Label(WatchAction.Clipboard)), mono, Dim);
            Type(new Rect(width - 356, y - 25, 314, 25), Words.Format("hud.throws", game.Tools.Remaining, game.Tools.Bars,
                Keys.Label(WatchAction.Throw), Keys.Label(WatchAction.Brace)),
                right, game.Tools.Remaining == 0 ? Dim : Ivory);
            Type(new Rect(width - 356, y, 314, 25), Words.Format("hud.torch", Mathf.CeilToInt(game.Player.Torch.Charge * 100),
                Keys.Label(WatchAction.Torch)),
                right, game.Player.Torch.Charge < 0.18f ? Alarm : Ivory);
            float focusTime = game.Listening.SecondsLeft(Time.time);
            string focusKey = game.Listening.Active ? "listen.active" : focusTime > 0 ? "listen.cooldown" : "listen.ready";
            Type(new Rect(x, y + 26, 350, 23), Words.Format(focusKey, Mathf.CeilToInt(focusTime), Keys.Label(WatchAction.Listen)),
                mono, game.Listening.Active ? Green : Dim);
            if (game.Player.Stamina < 0.99f)
            {
                Fill(new Rect(x, y - 12, 137, 3), WithAlpha(Ivory, 0.20f));
                Fill(new Rect(x, y - 12, 137 * game.Player.Stamina, 3), WithAlpha(Brass, 0.85f));
            }

            if (game.Player.IsHidden)
            {
                Prompt(Words.Format("hide.exit", Keys.Label(WatchAction.Use)), height * 0.57f, Green);
                Prompt(Words.Get("hide.still"), height * 0.57f + 32, Dim);
            }
            else
            {
                Fill(new Rect(width / 2 - 1.4f, height / 2 - 1.4f, 2.8f, 2.8f), WithAlpha(Ivory, 0.79f));
                Interactable target = game.Player.Target;
                if (target != null && target.isActiveAndEnabled)
                {
                    Prompt(Words.Format("interact", target.Prompt, Keys.Label(WatchAction.Use)), height * 0.545f, Ivory);
                    if (!string.IsNullOrEmpty(target.AlternatePrompt))
                        Prompt(Words.Format("alternate", target.AlternatePrompt, Keys.Label(WatchAction.Brace)), height * 0.545f + 33, Brass);
                }
            }

            if (!string.IsNullOrEmpty(game.Message))
            {
                var subtitle = new Rect(width / 2 - 416, height - 149, 832, 62);
                Fill(subtitle, WithAlpha(Ink, 0.91f));
                Fill(new Rect(subtitle.x, subtitle.y + 13, 2, 36), Brass);
                center.wordWrap = true;
                Type(new Rect(subtitle.x + 23, subtitle.y + 2, subtitle.width - 46, subtitle.height - 4),
                    game.Message, center, Ivory);
                center.wordWrap = false;
            }
            PhoneCaption(height - (string.IsNullOrEmpty(game.Message) ? 149 : 196));
            if (Time.unscaledTime < arcadeCardUntil)
            {
                float alpha = Mathf.Clamp01((arcadeCardUntil - Time.unscaledTime) / 0.55f);
                var card = new Rect(width * 0.5f - 248, height * 0.18f, 496, 81);
                Fill(card, WithAlpha(Ink, alpha * 0.91f));
                Fill(new Rect(card.x, card.y, card.width, 2), WithAlpha(Brass, alpha));
                Copy(card.x + 24, card.y + 9, card.width - 48, 64, "arcade.start", display, WithAlpha(Ivory, alpha), 51);
            }
        }

        private void PhoneCaption(float top)
        {
            string line = game.World.Phone?.Caption;
            if (string.IsNullOrEmpty(line))
                return;

            float span = Mathf.Min(width - 100, 1300);
            var box = new Rect((width - span) / 2, top, span, 39);
            Fill(box, WithAlpha(Ink, 0.95f));
            Fill(new Rect(box.x, box.y + 6, 2, box.height - 12), Brass);
            center.wordWrap = true;
            Type(new Rect(box.x + 16, box.y, box.width - 32, box.height), line, center, Ivory, 16);
            center.wordWrap = false;
        }

        private void ReelTransport(OfficeReel reel)
        {
            var status = new Rect(width - 453, 88, 400, 106);
            Fill(status, WithAlpha(Ink, 0.93f));
            float x = status.x + 18;
            Type(new Rect(x, status.y + 8, 363, 24),
                Words.Format(reel.Playing ? "reel.time_play" : "reel.time_stop", ReelAnomalies.Clock(reel.Position)), mono, Ivory);
            var track = new Rect(x, status.y + 40, 364, 3);
            Fill(track, WithAlpha(Green, 0.32f));
            Fill(new Rect(track.x, track.y, track.width * reel.Position / ReelAnomalies.TapeEnds, track.height), Green);
            Type(new Rect(x, status.y + 49, 364, 23),
                Words.Format("reel.controls", Keys.Label(WatchAction.Left), Keys.Label(WatchAction.Right),
                    Keys.Label(WatchAction.Use)), mono, Ivory, 14);
            int pins = 0;
            for (int i = 0; i < ReelAnomalies.Count; i++)
                if (game.Save.HasReelPin(i))
                    pins++;
            Type(new Rect(x, status.y + 75, 364, 23),
                Words.Format(reel.CanPin ? "reel.controls_pin" : "reel.controls_count", pins, Keys.Label(WatchAction.Brace)),
                mono, reel.CanPin ? Green : Dim, 14);
        }

        private void VideoHud(Camcorder video)
        {
            var frame = new Rect(90, 100, width - 180, height - 200);
            Marks(frame, 26, WithAlpha(Green, 0.72f));
            Copy(frame.x + 19, frame.y + 9, 245, 26, video.Recording ? "video.rec" : "tape.deck",
                mono, video.Recording ? Alarm : Green);
            Type(new Rect(frame.xMax - 300, frame.y + 9, 280, 26),
                Words.Format("video.status", Mathf.CeilToInt(video.Charge * 100), video.Recorded), right, Green);
            if (video.Recording)
                Fill(new Rect(width / 2 - 48, height / 2 + 22, 96 * video.Progress, 3), Alarm);
        }

        private void Clipboard(Rect frame)
        {
            Fill(new Rect(frame.x + 7, frame.y + 8, frame.width, frame.height), new Color(0, 0, 0, 0.5f));
            Fill(frame, BarnArt.Color(0xb49b74));
            Fill(new Rect(frame.x + 10, frame.y + 10, frame.width - 20, frame.height - 20), BarnArt.Color(0xe2d0a9));
            Fill(new Rect(frame.center.x - 62, frame.y - 4, 124, 20), BarnArt.Color(0x5a5650));
            if (game.IsAnnex)
            {
                Copy(frame.x + 25, frame.y + 31, frame.width - 50, 47, "arcade.clipboard", display, Ink, 35);
                for (int i = 0; i < ArcadeAnnex.SiteCount; i++)
                {
                    float row = frame.y + 117 + i * 78;
                    Fill(new Rect(frame.x + 28, row, frame.width - 58, 1), WithAlpha(Ink, 0.24f));
                    string state = Words.Get(game.HasCurrentRecording(i) ? "clipboard.checked" : "clipboard.blank");
                    Type(new Rect(frame.x + 28, row + 10, 350, 28),
                        state + "  " + Words.Get($"arcade.site.{i}"), mono, Ink);
                }
                Copy(frame.x + 28, frame.yMax - 72, frame.width - 55, 49,
                    game.World.Annex.ExitOpen ? "arcade.exit_open" : "arcade.footage_hint", paragraph, Ink, 16);
                return;
            }
            Copy(frame.x + 25, frame.y + 31, frame.width - 50, 47, "clipboard.title", display, Ink, 40);
            Type(new Rect(frame.x + 27, frame.y + 85, 348, 24), game.IsBarnArcade ? Words.Get("arcade.clipboard") : Words.Format("clipboard.serial", game.Night),
                mono, BarnArt.Color(0x605641));
            for (int index = 0; index < ObjectiveTracker.Total; index++)
            {
                var evidence = (Evidence)index;
                float y = frame.y + 122 + index * 64;
                float x = frame.x + 28;
                Fill(new Rect(x, y, frame.width - 58, 1), WithAlpha(Ink, 0.24f));
                string state = Words.Get(game.Objectives.Has(evidence) ? "clipboard.checked" : "clipboard.blank");
                Type(new Rect(x, y + 7, 354, 27), state + "  " + Words.Get("item." + evidence), mono, Ink);
                Copy(x + 47, y + 33, 308, 24, "where." + game.EvidenceSlot + "." + evidence, mono,
                    BarnArt.Color(0x635844), 13);
            }

            Copy(frame.x + 28, frame.yMax - 48, frame.width - 58, 35, game.ClipboardFooter, mono, Ink, 13);
        }

        private void Prompt(string value, float y, Color color)
        {
            Vector2 size = center.CalcSize(new GUIContent(value));
            Rect box = new Rect(width / 2 - size.x / 2 - 13, y, size.x + 26, 27);
            Fill(box, new Color(0.015f, 0.021f, 0.015f, 0.83f));
            Type(box, value, center, color);
        }

        private void PauseCard()
        {
            Rect panel = Panel(536, 534);
            float x = panel.x + 38;
            float y = panel.y + 36;
            Copy(x, y, 459, 24, "pause.label", mono, Brass);
            Copy(x, y + 32, 459, 72, "pause.title", display, Ivory);

            if (Button(new Rect(x, y + 131, 460, 51), Words.Get("pause.resume"), true))
                game.Resume();
            if (Button(new Rect(x, y + 193, 460, 49), Words.Get("menu.testimony")))
                page = Page.Testimony;
            if (Button(new Rect(x, y + 252, 460, 49), Words.Get("menu.settings")))
                page = Page.Settings;
            if (Button(new Rect(x, y + 311, 460, 49), Words.Get("report.quit")))
                game.ReturnToTitle();

            Type(new Rect(x, y + 397, 459, 65),
                Words.Format("pause.help", Keys.Label(WatchAction.Forward), Keys.Label(WatchAction.Left),
                    Keys.Label(WatchAction.Back), Keys.Label(WatchAction.Right), Keys.Label(WatchAction.Sprint),
                    Keys.Label(WatchAction.Crouch), Keys.Label(WatchAction.Use), Keys.Label(WatchAction.Torch),
                    Keys.Label(WatchAction.Video), Keys.Label(WatchAction.Listen)), paragraph, Dim, 15);
        }

        private void DrawPage()
        {
            switch (page)
            {
                case Page.Settings:
                    Settings();
                    break;
                case Page.Testimony:
                    Testimony();
                    break;
                case Page.Credits:
                    Credits();
                    break;
                case Page.Controls:
                    DrawControls();
                    break;
            }
        }

        private void DrawControls()
        {
            Rect panel = Panel(936, 715);
            float x = panel.x + 42;
            float top = panel.y + 31;
            Copy(x, top, 560, 73, "menu.controls", display, Ivory);
            Type(new Rect(x, top + 74, 832, 36), controlsStatus ?? Words.Get("controls.hint"), mono,
                controlsStatus == null ? Dim : Alarm);

            Event evt = Event.current;
            if (listeningForKey.HasValue && evt.type == EventType.KeyDown)
            {
                if (evt.keyCode != KeyCode.Escape)
                {
                    if (Keys.TryBind(listeningForKey.Value, evt.keyCode))
                    {
                        listeningForKey = null;
                        controlsStatus = null;
                    }
                    else
                        controlsStatus = Words.Get(ControlBindings.CanBind(evt.keyCode)
                            ? "controls.duplicate" : "controls.reserved");
                }
                evt.Use();
            }

            int index = 0;
            foreach (WatchAction action in ControlBindings.Actions)
            {
                int column = index / 8;
                float rowX = x + column * 430;
                float rowY = top + 128 + (index % 8) * 54;
                Copy(rowX, rowY, 231, 38, "controls.action." + action, mono, Ivory);
                bool selected = listeningForKey == action;
                if (Button(new Rect(rowX + 228, rowY, 181, 38),
                    selected ? Words.Get("controls.listening") : Keys.Label(action), selected))
                {
                    listeningForKey = action;
                    controlsStatus = null;
                }
                index++;
            }

            if (Button(new Rect(x, top + 580, 230, 49), Words.Get("menu.back")))
                ResetPages();
            if (Button(new Rect(panel.xMax - 282, top + 580, 240, 49), Words.Get("controls.reset"), true))
            {
                Keys.Reset();
                listeningForKey = null;
                controlsStatus = null;
            }
        }

        private void Settings()
        {
            Rect panel = Panel(640, 610);
            float x = panel.x + 42;
            float top = panel.y + 34;
            Copy(x, top, 560, 27, "settings.label", mono, Brass);
            Copy(x, top + 31, 560, 72, "menu.settings", display, Ivory);

            BarnSettings settings = game.Save.settings;
            SettingsChange change = new SettingsChange();
            settings.master = Slider("settings.master", x, top + 126, settings.master, 0, 1, ref change);
            settings.music = Slider("settings.music", x, top + 178, settings.music, 0, 1, ref change);
            settings.effects = Slider("settings.sfx", x, top + 230, settings.effects, 0, 1, ref change);
            settings.sensitivity = Slider("settings.sensitivity", x, top + 282, settings.sensitivity, 0.25f, 2.5f, ref change);
            settings.fullscreen = Toggle("settings.fullscreen", x, top + 333, settings.fullscreen, ref change);
            settings.invertY = Toggle("settings.invert", x, top + 385, settings.invertY, ref change);
            if (change.Value)
                game.ApplySettings();
            if (Button(new Rect(x, top + 468, 250, 48), Words.Get("menu.back"), true))
            {
                game.Store();
                page = Page.None;
            }
            if (game.Mode == GameMode.Title &&
                Button(new Rect(x + 273, top + 468, 250, 48), Words.Get("menu.credits")))
                page = Page.Credits;
            if (Event.current.type == EventType.MouseUp)
                game.Store();
        }

        private struct SettingsChange { public bool Value; }

        private float Slider(string key, float x, float y, float value, float min, float max, ref SettingsChange change)
        {
            Copy(x, y, 235, 31, key, mono, Ivory);
            Fill(new Rect(x + 240, y + 14, 239, 4), WithAlpha(Ivory, 0.17f));
            Fill(new Rect(x + 240, y + 14, 239 * Mathf.InverseLerp(min, max, value), 4), Brass);
            GUI.color = new Color(Ivory.r, Ivory.g, Ivory.b, 0.66f);
            float next = GUI.HorizontalSlider(new Rect(x + 236, y + 13, 248, 20), value, min, max, slider, sliderHandle);
            GUI.color = Color.white;
            Type(new Rect(x + 476, y, 79, 31), value.ToString(max == 1 ? "P0" : "0.00"), right, Dim);
            change.Value |= !Mathf.Approximately(value, next);
            return next;
        }

        private bool Toggle(string key, float x, float y, bool value, ref SettingsChange change)
        {
            Copy(x, y, 325, 35, key, mono, Ivory);
            if (Button(new Rect(x + 414, y, 141, 35), Words.Get(value ? "settings.on" : "settings.off")))
            {
                change.Value = true;
                return !value;
            }
            return value;
        }

        private Vector2 testimonyScroll;
        private void Testimony()
        {
            Rect panel = Panel(820, 793);
            float x = panel.x + 40;
            float y = panel.y + 35;
            int slot = game.World.Annex == null ? game.EvidenceSlot : game.Night;
            Copy(x, y, 740, 28, "testimony.label", mono, Brass);
            Copy(x, y + 25, 740, 72, "menu.testimony", display, Ivory);
            testimonyScroll = GUI.BeginScrollView(new Rect(x, y + 108, 740, 475), testimonyScroll, new Rect(0, 0, 710, 780));
            float panelX = x;
            x = 0;
            float row = 0;
            foreach (Mascot mascot in System.Enum.GetValues(typeof(Mascot)))
            {
                int bit = 1 << (int)mascot;
                if ((game.Save.approaches & bit) != 0)
                {
                    Type(new Rect(x, row, 700, 24), $"{mascot} approached the player.", paragraph, Ivory, 16);
                    row += 24;
                }
                if ((game.Save.catches & bit) != 0)
                {
                    Type(new Rect(x, row, 700, 24), $"{mascot} caught the player.", paragraph, Ivory, 16);
                    row += 24;
                }
            }
            for (int index = 0; index < ObjectiveTracker.Total; index++)
            {
                var item = (Evidence)index;
                if (!game.Save.HasFiledEvidence(slot, item))
                    continue;
                Fill(new Rect(x, row, 740, 1), WithAlpha(Ivory, 0.25f));
                Type(new Rect(x, row + 4, 740, 20), Words.Get("item." + item), mono, Brass, 14);
                Type(new Rect(x, row + 22, 735, 23), Words.Get($"beat.{slot}.{item}"), paragraph, Ivory, 16);
                row += 46;
            }
            for (int cue = 0; cue < ReelAnomalies.Count; cue++)
            {
                if (!game.Save.HasReelPin(cue))
                    continue;
                Type(new Rect(x, row, 740, 26), ReelAnomalies.ArchiveEntry(cue), paragraph, Green, 15);
                row += 28;
            }
            if (game.Save.ArcadeTestimoniesFiled)
            {
                foreach (Mascot speaker in new[] { Mascot.Milo, Mascot.Pip, Mascot.Barnaby, Mascot.Hollow })
                {
                    Type(new Rect(x, row + 5, 740, 27), Words.Format("testimony.line", speaker,
                        Words.Get($"testimony.{speaker}")), paragraph, Ivory, 16);
                    row += 30;
                }
            }
            else if (row == 0)
                Copy(x, row + 5, 740, 32, "testimony.empty", paragraph, Dim);

            string tape = game.Save.HasTape(slot) ? "testimony.tape.watched" :
                game.Save.TapeUnlocked(slot) ? "testimony.tape.unfiled" : "testimony.tape.missing";
            if (game.Save.OfficeEvidenceFiled)
                Copy(x, row + 5, 740, 26, "office.archive", paragraph, Green, 16);
            GUI.EndScrollView();
            x = panelX;
            Copy(x, y + 594, 740, 28, tape, mono, Green);
            int footageSlot = game.World.Annex?.Open == true ? 2 : game.EvidenceSlot;
            Type(new Rect(x, y + 622, 740, 26), Words.Format("testimony.video", game.Save.RecordingCount(footageSlot)),
                mono, Dim);
            if (Button(new Rect(x, y + 662, 240, 45), Words.Get("menu.back"), true))
                page = Page.None;
        }

        private void Credits()
        {
            Rect panel = Panel(680, 495);
            float x = panel.x + 40;
            float y = panel.y + 38;
            Copy(x, y, 599, 26, "title.eyebrow", mono, Brass);
            Copy(x, y + 31, 599, 80, "menu.credits", display, Ivory);
            Copy(x, y + 138, 595, 180, "credits.copy", paragraph, Ivory);
            if (Button(new Rect(x, y + 352, 244, 49), Words.Get("menu.back"), true))
                page = Page.None;
        }

        private void Report(string title, string eyebrow, string note, Color color)
        {
            Mascot? killer = game.Mode == GameMode.Dead ? game.LastMascot : null;
            ArcadeStatueKind? statue = game.Mode == GameMode.Dead ? game.LastStatue : null;
            float inset = killer.HasValue || statue.HasValue ? 113 : 0;
            Rect panel = Panel(736, 454 + inset);
            float x = panel.x + 42;
            float y = panel.y + 38;
            Copy(x, y, 650, 29, eyebrow, mono, color);
            Copy(x, y + 30, 650, 87, title, display, Ivory);
            if (game.Mode == GameMode.Dead)
                Copy(x, y + 132, 641, 79, note, paragraph, Dim);
            else
            {
                bool complete = game.Mode == GameMode.ShiftClear;
                string ending = game.Office != null ? "ending.office." : "ending.arcade.";
                ending += complete ? "filed" : "incomplete";
                Copy(x, y + 127, 640, 35, ending + ".first", paragraph, Ivory, 21);
                Copy(x, y + 169, 640, 35, ending + ".second", paragraph, Dim, 18);
            }
            if (inset > 0)
            {
                Fill(new Rect(x, y + 216, 642, 99), new Color(0.025f, 0.034f, 0.028f, 0.94f));
                Fill(new Rect(x, y + 216, 2, 99), Brass);
                Type(new Rect(x + 16, y + 228, 610, 21),
                    Words.Format("report.tip.header", (killer?.ToString() ?? statue.ToString()).ToUpperInvariant()), mono, Brass);
                string tip = killer is Mascot mascot ? DeathTip(mascot, game.CaptureDoor) : Words.Get($"report.tip.{statue}");
                Type(new Rect(x + 16, y + 257, 607, 51), tip, paragraph, Ivory);
            }
            string check = game.Office != null
                ? Words.Get(game.Office.Captured ? "office.saved" : "office.no_recording")
                : inset == 0 && game.World.Annex?.Open == true
                ? Words.Format("testimony.video", game.World.Annex.Recorded)
                : Words.Format("hud.inventory", game.Objectives.Count, ObjectiveTracker.Total);
            Type(new Rect(x, y + 220 + inset, 642, 29), check, mono, color);

            bool clear = game.Mode == GameMode.ShiftClear;
            string primary = game.ContinueToOffice ? "office.start" : clear ? "report.file" : "report.retry";
            if (Button(new Rect(x, y + 285 + inset, 300, 52), Words.Get(primary), true))
            {
                if (clear)
                    game.ContinueFromClear();
                else
                    game.Retry();
            }
            if ((!clear || game.ContinueToOffice) && Button(new Rect(x + 318, y + 285 + inset, 300, 52), Words.Get("report.quit")))
                game.ReturnToTitle();
        }

        internal static string DeathTip(Mascot mascot, WingDoor door = null) => mascot switch
        {
            Mascot.Barnaby => Words.Get("report.tip.Barnaby"),
            Mascot.Pip => Words.Get("report.tip.Pip"),
            Mascot.Hollow => Words.Format("report.tip.Hollow", WingDoor.ReadDuration(door)),
            Mascot.Milo => Words.Get("report.tip.Milo"),
            _ => throw new System.ArgumentOutOfRangeException(nameof(mascot))
        };

        private void Scare()
        {
            Fill(new Rect(0, 0, width, height), WithAlpha(Color.black, game.ScareFade));
            if (game.ScareFade >= 1)
                return;
            float bars = 1 - Mathf.Clamp01(game.ScareProgress * ScareSequence.Duration / 0.8f);
            Fill(new Rect(0, height * 0.086f, width, 3), WithAlpha(Ivory, 0.19f * bars));
            Fill(new Rect(0, height * 0.919f, width, 4), WithAlpha(Ivory, 0.23f * bars));
        }

        private Rect Panel(float wide, float tall)
        {
            Fill(new Rect(0, 0, width, height), new Color(0.02f, 0.025f, 0.02f, 0.71f));
            var panel = new Rect((width - wide) / 2, (height - tall) / 2, wide, tall);
            Fill(panel, new Color(0.066f, 0.082f, 0.068f, 0.98f));
            Fill(new Rect(panel.x, panel.y, panel.width, 2), Brass);
            Marks(new Rect(panel.x + 12, panel.y + 12, panel.width - 24, panel.height - 24),
                9, WithAlpha(Brass, 0.46f));
            return panel;
        }

        private bool Button(Rect box, string label, bool primary = false)
        {
            bool hover = box.Contains(Event.current.mousePosition);
            Color face = primary ? (hover ? Ivory : Brass) :
                (hover ? new Color(0.19f, 0.22f, 0.18f, 0.98f) : new Color(0.07f, 0.09f, 0.075f, 0.91f));
            Fill(box, face);
            if (!primary)
                Fill(new Rect(box.x, box.y, 2, box.height), WithAlpha(Brass, hover ? 0.93f : 0.34f));
            Type(new Rect(box.x + 17, box.y, box.width - 34, box.height), label,
                mono, primary ? Ink : Ivory);
            return GUI.Button(box, GUIContent.none, emptyButton);
        }

        private static void Marks(Rect box, float size, Color shade)
        {
            Fill(new Rect(box.x, box.y, size, 1), shade);
            Fill(new Rect(box.x, box.y, 1, size), shade);
            Fill(new Rect(box.xMax - size, box.y, size, 1), shade);
            Fill(new Rect(box.xMax, box.y, 1, size), shade);
            Fill(new Rect(box.x, box.yMax, size, 1), shade);
            Fill(new Rect(box.x, box.yMax - size, 1, size), shade);
            Fill(new Rect(box.xMax - size, box.yMax, size, 1), shade);
            Fill(new Rect(box.xMax, box.yMax - size, 1, size), shade);
        }

        private static void Copy(float x, float y, float w, float h, string key, GUIStyle style, Color tint,
            int size = 0) => Type(new Rect(x, y, w, h), Words.Get(key), style, tint, size);

        private static void Type(Rect box, string value, GUIStyle style, Color tint, int size = 0)
        {
            int previous = style.fontSize;
            if (size > 0)
                style.fontSize = size;
            style.normal.textColor = tint;
            GUI.Label(box, value, style);
            style.fontSize = previous;
        }

        private static void Fill(Rect box, Color tint) => Texture(box, Texture2D.whiteTexture, tint);

        private static void Texture(Rect box, Texture texture, Color tint)
        {
            GUI.color = tint;
            GUI.DrawTexture(box, texture);
            GUI.color = Color.white;
        }

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        private void OnDestroy()
        {
            Destroy(leftShade);
            Destroy(lowerShade);
        }
    }
}
