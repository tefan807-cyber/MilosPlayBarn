using UnityEngine;

namespace PlayBarn
{
    public sealed class HideSpot : Interactable
    {
        public Transform ViewPoint;
        public Transform Approach;
        public Transform Door;
        public float ClosedYaw;
        public float OpenYaw;
        public string Kind;
        public override string Prompt => Words.Get("hide." + Kind);
        public Vector3 SearchPoint => Approach.position;

        public override void Use(FirstPerson player)
        {
            if (player.IsHidden)
                return;

            SetDoor(false);
            player.Hide(this);
            player.Game.Audio.Play("fabric", transform.position, 0.36f);
            player.Game.Noise.Emit(ViewPoint.position, Kind == "locker" ? 4.2f : 2.4f);
        }

        public void Leave(FirstPerson player)
        {
            SetDoor(true);
            player.Unhide(Approach.position, Approach.eulerAngles.y);
            player.Game.Audio.Play("fabric", transform.position, 0.27f);
            player.Game.Noise.Emit(Approach.position + Vector3.up, 2.6f);
        }

        public void SetDoor(bool open)
        {
            if (Door != null)
                Door.localRotation = Quaternion.Euler(0, open ? OpenYaw : ClosedYaw, 0);
        }
    }
}
