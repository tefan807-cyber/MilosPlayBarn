using UnityEngine;
using UnityEngine.AI;

namespace BarnArcade.Environment
{
    [DisallowMultipleComponent]
    public sealed class BarnManualDoor : MonoBehaviour
    {
        public Transform panel;
        public BoxCollider panelCollider;
        public NavMeshObstacle obstacle;
        public AudioSource slideAudio;
        public Vector3 closedLocalPosition, openLocalPosition;
        public bool startsOpen;
        [Min(.1f)] public float metresPerSecond = 2.5f;
        public bool IsOpen { get { return panel && Vector3.Distance(panel.localPosition, openLocalPosition) < .02f; } }
        public bool TargetOpen { get; private set; }
        public bool IsMoving { get; private set; }
        private readonly Collider[] hits = new Collider[64];
        private void Awake() { SetImmediate(startsOpen); }
        private void OnDisable() { if (slideAudio) slideAudio.Stop(); }
        public void Toggle() { SetOpen(!TargetOpen); }
        public void SetOpen(bool open) { TargetOpen = open; }
        public void SetImmediate(bool open)
        {
            TargetOpen = open;
            if (panel) panel.localPosition = open ? openLocalPosition : closedLocalPosition;
            IsMoving = false;
            if (slideAudio) slideAudio.Stop();
        }
        private bool ActorInNextPosition(Vector3 next)
        {
            if (!panelCollider) return false;
            Vector3 delta = panel.parent.TransformVector(next-panel.localPosition);
            Vector3 center = panel.TransformPoint(panelCollider.center) + delta;
            Vector3 half = Vector3.Scale(panelCollider.size * .5f, panel.lossyScale) + Vector3.one*.025f;
            int count = Physics.OverlapBoxNonAlloc(center, half, hits, panel.rotation, ~0, QueryTriggerInteraction.Ignore);
            if (count == hits.Length) return true; // conservative if crowded
            for (int i=0;i<count;i++)
            {
                var hit=hits[i]; if (!hit || hit.transform.IsChildOf(transform)) continue;
                if (hit.GetComponentInParent<CharacterController>() || hit.GetComponentInParent<NavMeshAgent>() || hit.attachedRigidbody) return true;
            }
            return false;
        }
        private void Update()
        {
            if (!panel) return;
            Vector3 target = TargetOpen ? openLocalPosition : closedLocalPosition;
            Vector3 next = Vector3.MoveTowards(panel.localPosition,target,metresPerSecond*Time.deltaTime);
            bool moves = (next-panel.localPosition).sqrMagnitude > 1e-10f;
            if (moves && !ActorInNextPosition(next)) { panel.localPosition=next; IsMoving=true; }
            else IsMoving=false;
            if (slideAudio)
            {
                if (IsMoving && !slideAudio.isPlaying && slideAudio.clip) slideAudio.Play();
                if (!IsMoving && slideAudio.isPlaying) slideAudio.Stop();
            }
        }
    }
}
