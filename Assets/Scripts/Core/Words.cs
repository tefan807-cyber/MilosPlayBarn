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

        public static string Get(string key)
        {
            if (lookup == null)
            {
                TextAsset asset = Resources.Load<TextAsset>("English");
                Table table = JsonUtility.FromJson<Table>(asset.text);
                lookup = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (Row row in table.text)
                    lookup.Add(row.key, row.value);
            }

            return lookup[key];
        }

        public static string Format(string key, params object[] values) => string.Format(Get(key), values);
    }
}
