using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlayBarn
{
    internal sealed class LoreCard
    {
        internal const int Count = 12;
        internal const float ReadTime = 4f;
        internal const float FadeTime = 0.65f;
        private const string HistoryKey = "playbarn.lore.last";
        private readonly Canvas canvas;
        private readonly CanvasGroup opacity;
        private readonly TextMeshProUGUI line;
        private readonly Material matteMaterial;
        private readonly bool remember;
        private Action startShift;
        internal float StartedAt { get; private set; }
        internal int Last { get; private set; }
        internal bool Visible => canvas.enabled;
        internal float Alpha => opacity.alpha;

        internal LoreCard(Transform parent, bool remember)
        {
            this.remember = remember;
            Last = remember ? Mathf.Clamp(PlayerPrefs.GetInt(HistoryKey, -1), -1, Count - 1) : -1;
            var layer = new GameObject("Opening lore", typeof(RectTransform));
            layer.transform.SetParent(parent, false);
            canvas = layer.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            canvas.enabled = false;
            var scaler = layer.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 900);
            scaler.matchWidthOrHeight = 0.5f;
            opacity = layer.AddComponent<CanvasGroup>();
            opacity.interactable = false;
            opacity.blocksRaycasts = false;

            var matte = AddRect("Black screen", layer.transform, Vector2.zero, Vector2.one).AddComponent<Image>();
            matte.color = Color.black;
            matteMaterial = new Material(Resources.Load<Shader>("Shaders/LoreMatte"));
            matte.material = matteMaterial;
            matte.raycastTarget = false;
            line = AddRect("Barn fact", layer.transform, new Vector2(0.13f, 0.33f), new Vector2(0.87f, 0.67f))
                .AddComponent<TextMeshProUGUI>();
            line.font = Resources.Load<TMP_FontAsset>("Fonts/MetalMania-SDF");
            line.fontSize = 52;
            line.alignment = TextAlignmentOptions.Center;
            line.richText = false;
            line.color = BarnArt.Color(0xe2cfb1);
            line.raycastTarget = false;
        }

        internal void Show(float now, Action enterShift)
        {
            Last = Pick(Last);
            if (remember)
            {
                PlayerPrefs.SetInt(HistoryKey, Last);
                PlayerPrefs.Save();
            }
            line.text = Fact(Last);
            StartedAt = now;
            opacity.alpha = 1;
            startShift = enterShift;
            canvas.enabled = true;
        }

        internal void Tick(float now)
        {
            if (!Visible)
                return;

            float elapsed = now - StartedAt;
            if (elapsed < ReadTime)
                return;

            Action enterShift = startShift;
            startShift = null;
            enterShift?.Invoke();
            opacity.alpha = 1f - Mathf.SmoothStep(0f, 1f, (elapsed - ReadTime) / FadeTime);
            if (opacity.alpha <= 0)
                canvas.enabled = false;
        }

        internal void Dispose() => UnityEngine.Object.Destroy(matteMaterial);

        internal static string Fact(int index) => Words.Get($"lore.{index}");

        internal static int Pick(int last)
        {
            if (last < 0)
                return UnityEngine.Random.Range(0, Count);
            int index = UnityEngine.Random.Range(0, Count - 1);
            return index >= last ? index + 1 : index;
        }

        private static GameObject AddRect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var node = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)node.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return node;
        }
    }
}
