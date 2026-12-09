using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PlayBarn
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPerson : MonoBehaviour
    {
        internal const float DefaultFieldOfView = 62f;
        private const float Standing = 1.79f;
        private const float Crouching = 1.12f;
        private const float Reach = 2.25f;
        private const float HoldToLeanSeconds = 0.18f;

        public BarnGame Game { get; private set; }
        public Camera View { get; private set; }
        public Interactable Target { get; private set; }
        public HideSpot Hiding { get; private set; }
        public Flashlight Torch { get; private set; }
        public Camcorder Video { get; private set; }
        public Vector3 Eyes => View.transform.position;
        public bool IsHidden => Hiding != null;
        internal bool MovementLocked => Game.Listening.Active;
        private ControlBindings Controls => Game.Controls;
        public bool IsCrouching { get; private set; }
        public float Stamina { get; private set; } = 1;

        private CharacterController body;
        private Transform head;
        private float yaw;
        private float pitch;
        private float cameraHeight = 1.66f;
        private float verticalVelocity;
        private float headMotion;
        private float footDistance;
        private float hidingYaw;
        private float nextRustle;
        private float lean;
        private float useKeyPressedAt = -1f;
        private readonly FootstepPattern footsteps = new FootstepPattern();
        private bool exhausted;

        public void Install(BarnGame game, Vector3 position, float angle)
        {
            Game = game;
            yaw = angle;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, angle, 0));
            gameObject.layer = BarnLayers.Player;
            body = GetComponent<CharacterController>();
            body.height = Standing;
            body.radius = 0.31f;
            body.center = new Vector3(0, Standing / 2, 0);
            body.stepOffset = 0.25f;
            body.minMoveDistance = 0;
            body.skinWidth = 0.035f;

            head = BarnArt.Node("Head", transform, Vector3.up * cameraHeight);
            View = head.gameObject.AddComponent<Camera>();
            View.fieldOfView = DefaultFieldOfView;
            View.nearClipPlane = 0.035f;
            View.farClipPlane = 90;
            View.clearFlags = CameraClearFlags.SolidColor;
            View.backgroundColor = BarnArt.Color(0x0d100e);
            View.allowMSAA = false;
            head.gameObject.AddComponent<AudioListener>();
            UniversalAdditionalCameraData cameraData = View.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            Torch = BarnArt.Node("Handheld torch", head, new Vector3(0.14f, -0.11f, 0.1f))
                .gameObject.AddComponent<Flashlight>();
            Torch.Install(game);
            Video = BarnArt.Node("VHS camcorder", head, Vector3.zero).gameObject.AddComponent<Camcorder>();
            Video.Install(game);
        }

        private void Update()
        {
            if (!Game.IsPlaying || Game.Lore.Visible)
            {
                useKeyPressedAt = -1f;
                return;
            }

            if (Controls.Pressed(WatchAction.Listen))
                Game.Listening.TryStart(Time.time);
            ReadLook();
            bool use = ReadUseKey(out bool leanRight);
            if (IsHidden)
            {
                UpdateHidden(use, leanRight);
                return;
            }

            if (!MovementLocked)
                Move(Time.deltaTime, Game.World.Deck.HandleStrafe(Time.deltaTime));
            Pose(Time.deltaTime, !MovementLocked && leanRight);
            FindTarget();
            if (use && Target != null)
                Target.Use(this);
            if (Game.IsPlaying && Controls.Pressed(WatchAction.Brace) && Target != null)
                Target.Alternate(this);
            if (Game.IsPlaying && Controls.Pressed(WatchAction.Throw))
                Game.Tools.Throw(this);
            if (Game.IsPlaying && Controls.Pressed(WatchAction.Torch))
                Torch.Toggle();
            if (Game.IsPlaying && Controls.Pressed(WatchAction.Video))
                Video.Toggle();
        }

        private bool ReadUseKey(out bool leanRight)
        {
            float now = Time.unscaledTime;
            if (Controls.Pressed(WatchAction.Use))
                useKeyPressedAt = now;

            bool tracked = useKeyPressedAt >= 0;
            bool held = tracked && now - useKeyPressedAt >= HoldToLeanSeconds;
            leanRight = Controls.Held(WatchAction.LeanRight) || (held && Controls.Held(WatchAction.Use));
            if (Controls.Held(WatchAction.Use))
                return false;

            useKeyPressedAt = -1f;
            return tracked && !held && Controls.Released(WatchAction.Use);
        }

        private void ReadLook()
        {
            BarnSettings settings = Game.Save.settings;
            yaw += Input.GetAxisRaw("Mouse X") * settings.sensitivity * 2.2f;
            float direction = settings.invertY ? 1f : -1f;
            pitch = Mathf.Clamp(pitch + Input.GetAxisRaw("Mouse Y") * direction * settings.sensitivity * 2.2f,
                IsHidden ? -24 : -84, IsHidden ? 24 : 84);
            if (IsHidden)
                yaw = hidingYaw + Mathf.Clamp(Mathf.DeltaAngle(hidingYaw, yaw), -23, 23);
            else
                yaw = Mathf.Repeat(yaw, 360);

            transform.rotation = Quaternion.Euler(0, yaw, 0);
        }

        private void Move(float delta, bool reviewing)
        {
            float x = reviewing ? 0 : Axis(WatchAction.Right, WatchAction.Left);
            float z = Axis(WatchAction.Forward, WatchAction.Back);
            Vector3 wish = Vector3.ClampMagnitude(transform.right * x + transform.forward * z, 1);
            bool wantsCrouch = Controls.Held(WatchAction.Crouch) || Controls.Held(WatchAction.CrouchAlternate);
            IsCrouching = wantsCrouch || (IsCrouching && CeilingBlocks());
            float height = IsCrouching ? Crouching : Standing;
            body.height = height;
            body.center = Vector3.up * (height / 2f);
            body.stepOffset = IsCrouching ? 0.16f : 0.25f;

            bool sprint = !IsCrouching && !exhausted && z > 0 && wish.sqrMagnitude > 0 && Controls.Held(WatchAction.Sprint);
            Stamina = Mathf.Clamp01(Stamina + (sprint ? -0.19f : 0.15f) * delta);
            if (Stamina <= 0)
                exhausted = true;
            if (Stamina > 0.31f)
                exhausted = false;

            float speed = sprint ? 4.65f : IsCrouching ? 1.38f : 2.55f;
            verticalVelocity = body.isGrounded && verticalVelocity < 0 ? -2.1f : verticalVelocity - 17 * delta;
            Vector3 previous = transform.position;
            body.Move((wish * speed + Vector3.up * verticalVelocity) * delta);
            Vector3 offset = transform.position - previous;
            offset.y = 0;
            float moved = offset.magnitude;

            headMotion += moved * (sprint ? 9.6f : 7f);
            if (moved < delta * 0.2f || !body.isGrounded)
                return;

            footDistance += moved;
            float stride = sprint ? 0.94f : IsCrouching ? 0.62f : 0.76f;
            if (footDistance >= stride)
            {
                footDistance -= stride;
                Step(sprint, IsCrouching);
            }
        }

        private bool CeilingBlocks()
        {
            Vector3 start = transform.position + Vector3.up * (Crouching - body.radius - 0.02f);
            Vector3 end = transform.position + Vector3.up * (Standing - body.radius);
            return Physics.CheckCapsule(start, end, body.radius - 0.035f, BarnLayers.Occlusion,
                QueryTriggerInteraction.Ignore);
        }

        internal void Step(bool sprint, bool crouch)
        {
            Surface surface = SurfaceUnderfoot(transform.position);
            var point = transform.position + Vector3.up * 0.19f;
            float multiplier = surface == Surface.Glass ? 1.52f : surface == Surface.Steel ? 1.22f :
                surface == Surface.Carpet ? 0.67f : surface == Surface.Dirt ? 0.82f : 1f;
            Game.Noise.Emit(point, (sprint ? 16.5f : crouch ? 1.45f : 5.8f) * multiplier, NoiseKind.Footstep);
            var cue = footsteps.Next(surface, 1f, sprint ? 0.75f : crouch ? 0.23f : 0.49f);
            Game.Audio.Play(cue.Clip, point, cue.Gain, cue.Pitch);
        }

        internal static Surface SurfaceUnderfoot(Vector3 position)
        {
            if (Physics.Raycast(position + Vector3.up * 0.22f, Vector3.down,
                    out RaycastHit floor, 0.65f, BarnLayers.Occlusion, QueryTriggerInteraction.Ignore)
                && floor.collider.TryGetComponent(out FloorSurface material))
                return material.Kind;
            return Surface.Tile;
        }

        private void Pose(float delta, bool leanRight)
        {
            cameraHeight = Mathf.MoveTowards(cameraHeight, IsCrouching ? 1.0f : 1.65f, delta * 4.1f);
            float request = (leanRight ? 1 : 0) - (!MovementLocked && Controls.Held(WatchAction.LeanLeft) ? 1 : 0);
            float targetLean = request * 0.29f;

            if (Mathf.Abs(targetLean) > 0.001f)
            {
                Vector3 at = transform.position + Vector3.up * cameraHeight;
                Vector3 side = transform.right * Mathf.Sign(request);
                if (Physics.SphereCast(at, 0.09f, side, out RaycastHit obstacle, 0.31f, BarnLayers.Occlusion,
                    QueryTriggerInteraction.Ignore))
                    targetLean = Mathf.Sign(request) * Mathf.Max(0, obstacle.distance - 0.04f);
            }

            lean = Mathf.MoveTowards(lean, targetLean, delta * 1.6f);
            Vector3 horizontal = body.velocity;
            horizontal.y = 0;
            float bob = Mathf.Min(horizontal.magnitude * 0.008f, 0.045f);
            head.localPosition = new Vector3(lean + Mathf.Sin(headMotion * 0.5f) * bob * 0.36f,
                cameraHeight + Mathf.Sin(headMotion) * bob, 0);
            head.localRotation = Quaternion.Euler(pitch, 0, -lean * 21);
        }

        private void FindTarget()
        {
            Target = null;
            if (Physics.Raycast(head.position, head.forward, out RaycastHit hit, Reach,
                BarnLayers.Occlusion, QueryTriggerInteraction.Ignore))
                Target = hit.collider.GetComponentInParent<Interactable>();
        }

        public void Hide(HideSpot spot)
        {
            Torch.Extinguish();
            Video.Stop();
            Target = null;
            Hiding = spot;
            body.enabled = false;
            transform.SetPositionAndRotation(spot.ViewPoint.position, spot.ViewPoint.rotation);
            hidingYaw = transform.eulerAngles.y;
            yaw = hidingYaw;
            pitch = 0;
            head.localPosition = Vector3.zero;
            head.localRotation = Quaternion.identity;
            nextRustle = Time.time + 0.34f;
        }

        private void UpdateHidden(bool use, bool leanRight)
        {
            head.localRotation = Quaternion.Euler(pitch, 0, 0);
            if (use)
            {
                Hiding.Leave(this);
                return;
            }

            bool fidget = Controls.Held(WatchAction.Forward) || Controls.Held(WatchAction.Left) || Controls.Held(WatchAction.Back) ||
                          Controls.Held(WatchAction.Right) || Controls.Held(WatchAction.Sprint) ||
                          Controls.Held(WatchAction.LeanLeft) || leanRight;
            if (!MovementLocked && fidget)
                RustleInHiding();
        }

        internal void RustleInHiding()
        {
            if (Hiding == null || Time.time < nextRustle)
                return;
            nextRustle = Time.time + 1.15f;
            Game.Audio.Play("fabric", Eyes, 0.31f);
            Game.Noise.Emit(Eyes, 7.8f, NoiseKind.HideFidget, Hiding);
        }

        public void Unhide(Vector3 at, float angle)
        {
            Hiding = null;
            yaw = angle;
            pitch = 0;
            lean = 0;
            footDistance = 0;
            cameraHeight = 1.03f;
            IsCrouching = true;
            body.height = Crouching;
            body.center = Vector3.up * (Crouching / 2f);
            transform.SetPositionAndRotation(at, Quaternion.Euler(0, angle, 0));
            head.localPosition = Vector3.up * cameraHeight;
            head.localRotation = Quaternion.identity;
            body.enabled = true;
        }

        internal void AimForTest(Vector3 point)
        {
            Vector3 direction = point - Eyes;
            yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            pitch = -Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            head.localRotation = Quaternion.Euler(pitch, 0, 0);
        }

        private float Axis(WatchAction positive, WatchAction negative) =>
            (Controls.Held(positive) ? 1 : 0) - (Controls.Held(negative) ? 1 : 0);
    }
}
