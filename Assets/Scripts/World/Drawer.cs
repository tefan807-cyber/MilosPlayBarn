using UnityEngine;

namespace PlayBarn
{
    public sealed class Drawer : Interactable
    {
        public Transform Tray;
        public Vector3 ClosedPosition;
        public EvidencePickup Contents;
        private bool open;

        public override string Prompt => Words.Get(open ? "drawer.close" : "drawer.open");

        public override void Use(FirstPerson player)
        {
            open = !open;
            if (Contents != null && !player.Game.Objectives.Has(Contents.Kind))
                Contents.gameObject.SetActive(open);
            player.Game.Audio.Play("drawer", transform.position, 0.7f);
            player.Game.Noise.Emit(transform.position + Vector3.up * 0.25f, 8.3f);
        }

        private void Update()
        {
            if (Tray != null)
                Tray.localPosition = Vector3.MoveTowards(Tray.localPosition,
                    ClosedPosition + (open ? Vector3.back * 0.45f : Vector3.zero), Time.deltaTime * 2.3f);
        }
    }
}
