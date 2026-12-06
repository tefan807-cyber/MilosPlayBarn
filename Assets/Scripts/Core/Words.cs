using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlayBarn
{
    public static class Words
    {
        [Serializable] private sealed class Row { public string key = string.Empty; public string value = string.Empty; }
        [Serializable] private sealed class Table { public Row[] text = Array.Empty<Row>(); }

        private static Dictionary<string, string> lookup;
        private static readonly HashSet<string> warnings = new HashSet<string>(StringComparer.Ordinal);

        public static string Get(string key)
        {
            if (lookup == null)
                Load();

            if (!string.IsNullOrWhiteSpace(key) && lookup.TryGetValue(key, out string value))
                return value;
            Warn("Missing text", key);
            return Fallback(key);
        }

        public static string Format(string key, params object[] values)
        {
            try
            {
                return string.Format(Get(key), values ?? Array.Empty<object>());
            }
            catch (FormatException)
            {
                Warn("Invalid text format", key);
                return Fallback(key);
            }
        }

        private static string Fallback(string key) => "[" + key + "]";

        private static void Warn(string issue, string key)
        {
            string message = issue + ": " + Fallback(key);
            if (warnings.Add(message))
                Debug.LogWarning(message);
        }

        private static void Load()
        {
            lookup = new Dictionary<string, string>(StringComparer.Ordinal);
            TextAsset asset = Resources.Load<TextAsset>("English");
            if (asset == null)
            {
                Warn("Missing text table", "English");
                return;
            }

            Table table;
            try
            {
                table = JsonUtility.FromJson<Table>(asset.text);
            }
            catch (ArgumentException)
            {
                Warn("Invalid text table", "English");
                return;
            }

            foreach (Row row in table?.text ?? Array.Empty<Row>())
            {
                if (row == null || string.IsNullOrWhiteSpace(row.key) || string.IsNullOrWhiteSpace(row.value))
                    continue;
                if (!lookup.TryAdd(row.key, row.value))
                    Warn("Duplicate text key", row.key);
            }
        }
    }
}
