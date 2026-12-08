using System;
using UnityEngine;

namespace PlayBarn
{
    internal enum WatchAction
    {
        Forward, Back, Left, Right, Sprint, Torch, Use, Crouch,
        CrouchAlternate, Video, Listen, LeanLeft, LeanRight, Throw, Brace, Clipboard
    }

    internal sealed class ControlBindings
    {
        internal static readonly WatchAction[] Actions = (WatchAction[])Enum.GetValues(typeof(WatchAction));

        private static readonly KeyCode[] DefaultKeys =
        {
            KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.LeftShift, KeyCode.F, KeyCode.E, KeyCode.C,
            KeyCode.LeftControl, KeyCode.V, KeyCode.L, KeyCode.Q, KeyCode.X, KeyCode.R, KeyCode.G, KeyCode.Tab
        };

        private readonly KeyCode[] keys = (KeyCode[])DefaultKeys.Clone();
        private string prefix;

        internal ControlBindings(string prefix)
        {
            this.prefix = prefix;
            if (prefix == null)
                return;

            var saved = new KeyCode[Actions.Length];
            foreach (WatchAction action in Actions)
                saved[(int)action] = (KeyCode)PlayerPrefs.GetInt(prefix + action, (int)DefaultKeys[(int)action]);

            var seen = new System.Collections.Generic.HashSet<KeyCode>();
            foreach (KeyCode key in saved)
                if (!CanBind(key) || !seen.Add(key))
                    return;
            Array.Copy(saved, keys, saved.Length);
        }

        internal void StopPersisting() => prefix = null;

        internal KeyCode Key(WatchAction action) => keys[(int)action];
        internal bool Held(WatchAction action) => Input.GetKey(Key(action));
        internal bool Pressed(WatchAction action) => Input.GetKeyDown(Key(action));
        internal bool Released(WatchAction action) => Input.GetKeyUp(Key(action));
        internal string Label(WatchAction action) => Key(action) switch
        {
            KeyCode.LeftShift => Words.Get("controls.key.left_shift"),
            KeyCode.RightShift => Words.Get("controls.key.right_shift"),
            KeyCode.LeftControl => Words.Get("controls.key.left_control"),
            KeyCode.RightControl => Words.Get("controls.key.right_control"),
            _ => Key(action).ToString().ToUpperInvariant()
        };

        internal static bool CanBind(KeyCode key) => key > KeyCode.None && key < KeyCode.Mouse0 &&
            key != KeyCode.Return && key != KeyCode.KeypadEnter && key != KeyCode.Escape && Enum.IsDefined(typeof(KeyCode), key);

        internal bool TryBind(WatchAction action, KeyCode key)
        {
            int owner = Array.IndexOf(keys, key);
            if (!CanBind(key) || owner >= 0 && owner != (int)action)
                return false;
            keys[(int)action] = key;
            if (prefix != null)
            {
                PlayerPrefs.SetInt(prefix + action, (int)key);
                PlayerPrefs.Save();
            }
            return true;
        }

        internal void Reset()
        {
            Array.Copy(DefaultKeys, keys, DefaultKeys.Length);
            if (prefix == null)
                return;
            foreach (WatchAction action in Actions)
                PlayerPrefs.DeleteKey(prefix + action);
            PlayerPrefs.Save();
        }
    }
}
