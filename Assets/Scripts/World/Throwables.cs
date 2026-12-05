using UnityEngine;

namespace PlayBarn
{
    public sealed class Throwables
    {
        private readonly BarnGame game;
        private readonly BarnArt art;
        private readonly Transform root;
        private readonly int total;
        public int Remaining { get; private set; }
        public int Bars { get; private set; }
        private float nextThrow;

        public Throwables(BarnGame game, BarnArt art, Transform root, int total, int bars)
        {
            this.game = game;
            this.art = art;
            this.root = root;
            Remaining = this.total = total;
            Bars = bars;
        }

        public bool ConsumeBar()
        {
            if (Bars > 0)
            {
                Bars--;
                return true;
            }

            game.Say("tool.nobars", 2.4f);
            return false;
        }

        public void Throw(FirstPerson player)
        {
            if (Time.time < nextThrow)
                return;
            if (Remaining == 0)
            {
                game.Say("tool.empty", 2.4f);
                return;
            }

            Vector3 eyes = player.Eyes;
            Vector3 direction = player.View.transform.forward;
            if (Physics.SphereCast(eyes, 0.14f, direction, out _, 0.62f, BarnLayers.Occlusion,
                QueryTriggerInteraction.Ignore))
            {
                game.Say("tool.noroom", 1.5f);
                return;
            }

            bool plate = (total - Remaining) % 2 == 1;
            Remaining--;
            nextThrow = Time.time + 0.55f;
            Vector3 start = eyes + direction * 0.56f;
            Transform node = BarnArt.Node(plate ? "Thrown plate" : "Thrown can", root,
                root.InverseTransformPoint(start));
            node.gameObject.layer = BarnLayers.Loose;
            art.Shape("Shell", node, PrimitiveType.Cylinder, Vector3.zero,
                plate ? new Vector3(0.24f, 0.012f, 0.24f) : new Vector3(0.13f, 0.105f, 0.13f),
                plate ? art.Cream : art.Brass);
            var collider = node.gameObject.AddComponent<BoxCollider>();
            collider.size = plate ? new Vector3(0.23f, 0.035f, 0.23f) : new Vector3(0.13f, 0.2f, 0.13f);
            Rigidbody body = node.gameObject.AddComponent<Rigidbody>();
            body.mass = plate ? 0.18f : 0.09f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.linearVelocity = direction * 10.5f + Vector3.up * 1.45f;
            body.angularVelocity = player.transform.right * 14f;
            var impact = node.gameObject.AddComponent<ThrowableImpact>();
            impact.Install(game, plate);
            game.Noise.Emit(eyes, 2.6f);
        }
    }

    public sealed class ThrowableImpact : MonoBehaviour
    {
        private BarnGame game;
        private bool plate;
        private int impacts;
        private float nextImpact;

        public void Install(BarnGame game, bool plate)
        {
            this.game = game;
            this.plate = plate;
            Destroy(gameObject, 35);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (Time.time < nextImpact || impacts >= 3 || collision.relativeVelocity.sqrMagnitude < 1.15f)
                return;

            Vector3 at = collision.GetContact(0).point + Vector3.up * 0.12f;
            game.Audio.Play(plate ? "plate" : "can", at, impacts == 0 ? 0.9f : 0.32f);
            game.Noise.Emit(at, impacts == 0 ? plate ? 22 : 18 : 4.5f);
            impacts++;
            nextImpact = Time.time + 0.19f;
        }
    }
}
