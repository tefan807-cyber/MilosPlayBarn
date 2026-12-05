using System;
using UnityEngine;

namespace PlayBarn
{
    public enum Evidence { Tape, Fuse, Doll, Drawing, Key }

    public sealed class ObjectiveTracker
    {
        public const int Total = 5;
        public int Count { get; private set; }
        public bool Complete => Count == Total;
        private int collected;

        public event Action<Evidence> Collected;

        public bool Has(Evidence evidence) => (collected & (1 << (int)evidence)) != 0;

        public bool Take(Evidence evidence)
        {
            if (!Enum.IsDefined(typeof(Evidence), evidence) || Has(evidence))
                return false;
            collected |= 1 << (int)evidence;
            Count++;
            Collected?.Invoke(evidence);
            return true;
        }
    }

    public sealed class EvidencePickup : Interactable
    {
        public Evidence Kind;
        public override string Prompt => Words.Get("take") + " " + Words.Get("item." + Kind);
        public override void Use(FirstPerson player)
        {
            if (player.Game.Objectives.Take(Kind))
            {
                player.Game.Audio.Play("pickup", transform.position, 0.36f);
                player.Game.Noise.Emit(transform.position, 2.1f);
                gameObject.SetActive(false);
            }
        }
    }
}
