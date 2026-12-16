using UnityEngine;

namespace TruckCamper
{
    /// <summary>Игрок от первого лица: ходьба, бег, прыжок, присед, лестница, покачивание камеры,
    /// «прилипание» к движущемуся кузову грузовика и посадка за руль.</summary>
    [DefaultExecutionOrder(50)]
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [SerializeField] private Transform head;
        [SerializeField] private Camera playerCamera;

        public Camera PlayerCamera => playerCamera;
        public Transform Head => head;
        public bool Seated { get; private set; }
        public float Yaw => yaw;
        public float Pitch => pitch;
        /// <summary>Скорость платформы под ногами (чтобы брошенные предметы не отставали).</summary>
        public Vector3 CarryVelocity => onPlatform && truck != null ? truck.Body.linearVelocity : Vector3.zero;
        public bool OnPlatform => onPlatform;

        private CharacterController cc;
        private TruckController truck;
        private AudioSource stepAudio;
        private float yaw, pitch, seatYaw, vy, bobTimer, lastStepPhase;
        private Vector3 horizontalVel;
        private bool onPlatform;
        private Vector3 platformLocal;
        private float platformYaw;

        private GameSettings S => GameBootstrap.Settings;

        private void Awake()
        {
            cc = GetComponent<CharacterController>();
            cc.stepOffset = 0.5f;
            cc.slopeLimit = 50f;
            stepAudio = gameObject.AddComponent<AudioSource>();
            stepAudio.spatialBlend = 0f;
            stepAudio.volume = 0.35f;
        }

        private void Start()
        {
            truck = FindFirstObjectByType<TruckController>();
            yaw = transform.eulerAngles.y;
        }

        private void Update()
        {
            var input = PlayerInput.Instance;
            if (input == null || S == null) return;
            float dt = Time.deltaTime;
            bool ui = CursorState.UiOpen;

            if (Seated)
            {
                head.localPosition = Vector3.zero;
                if (!ui) SeatLook(input.Look);
                return;
            }

            ApplyPlatform();

            if (!ui)
            {
                Vector2 look = input.Look;
                yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Присед (не встаём, если над головой потолок)
            float targetHeight = (!ui && input.Crouch) ? S.crouchHeight : S.standHeight;
            if (targetHeight > cc.height &&
                Physics.Raycast(transform.position + Vector3.up * (cc.height - 0.1f), Vector3.up,
                    targetHeight - cc.height + 0.15f, ~0, QueryTriggerInteraction.Ignore))
                targetHeight = cc.height;
            cc.height = Mathf.MoveTowards(cc.height, targetHeight, 6f * dt);
            cc.center = new Vector3(0f, cc.height * 0.5f, 0f);
            bool crouching = cc.height < (S.standHeight + S.crouchHeight) * 0.5f;

            // Ходьба
            Vector2 mv = ui ? Vector2.zero : input.Move;
            float speed = crouching ? S.crouchSpeed : (!ui && input.Sprint && mv.y > 0.1f ? S.runSpeed : S.walkSpeed);
            Vector3 wish = (transform.right * mv.x + transform.forward * mv.y);
            wish = Vector3.ClampMagnitude(wish, 1f) * speed;
            float accel = cc.isGrounded ? 28f : 6f;
            horizontalVel = Vector3.MoveTowards(horizontalVel, wish, accel * dt);

            // Лестница, гравитация, прыжок
            bool onLadder = Ladder.IsOnLadder(transform.position + Vector3.up * 0.9f);
            if (onLadder)
            {
                vy = mv.y > 0.1f ? S.climbSpeed : (mv.y < -0.1f ? -S.climbSpeed : 0f);
                if (!ui && input.JumpPressed) vy = 4f;
            }
            else
            {
                if (cc.isGrounded && vy < 0f) vy = -2f;
                if (!ui && cc.isGrounded && !crouching && input.JumpPressed)
                    vy = Mathf.Sqrt(2f * S.gravity * S.jumpHeight);
                vy -= S.gravity * dt;
            }

            cc.Move((horizontalVel + Vector3.up * vy) * dt);

            UpdateHead(dt);
            RememberPlatform();
        }

        // ---------- Грузовик как движущаяся платформа ----------

        private void ApplyPlatform()
        {
            if (!onPlatform || truck == null) return;
            Vector3 target = truck.transform.TransformPoint(platformLocal);
            Vector3 delta = target - transform.position;
            if (delta.sqrMagnitude > 1e-8f) cc.Move(delta);
            yaw += Mathf.DeltaAngle(platformYaw, truck.transform.eulerAngles.y);
        }

        private void RememberPlatform()
        {
            onPlatform = truck != null && truck.IsInCarryBounds(transform.position + Vector3.up * 0.5f);
            if (!onPlatform) return;
            platformLocal = truck.transform.InverseTransformPoint(transform.position);
            platformYaw = truck.transform.eulerAngles.y;
        }

        // ---------- Камера ----------

        private void UpdateHead(float dt)
        {
            Vector3 flat = new Vector3(cc.velocity.x, 0f, cc.velocity.z);
            if (onPlatform && truck != null)
            {
                Vector3 v = truck.Body.linearVelocity;
                flat -= new Vector3(v.x, 0f, v.z); // ходьба относительно кузова
            }
            float planar = flat.magnitude;
            Vector3 bob = Vector3.zero;
            if (cc.isGrounded && planar > 0.2f)
            {
                bobTimer += planar * dt * S.bobPerMeter * Mathf.PI;
                bob = new Vector3(Mathf.Sin(bobTimer) * S.bobAmount * 0.5f, Mathf.Abs(Mathf.Sin(bobTimer)) * S.bobAmount, 0f);
                float phase = Mathf.Floor(bobTimer / Mathf.PI);
                if (phase != lastStepPhase)
                {
                    lastStepPhase = phase;
                    stepAudio.pitch = Random.Range(0.85f, 1.15f);
                    stepAudio.PlayOneShot(ProceduralAudio.Step);
                }
            }
            head.localPosition = Vector3.Lerp(head.localPosition, new Vector3(0f, cc.height - 0.15f, 0f) + bob, 12f * dt);
            head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void SeatLook(Vector2 look)
        {
            seatYaw = Mathf.Clamp(seatYaw + look.x, -S.seatLookYaw, S.seatLookYaw);
            pitch = Mathf.Clamp(pitch - look.y, -60f, 60f);
            head.localRotation = Quaternion.Euler(pitch, seatYaw, 0f);
        }

        // ---------- Посадка и телепорт ----------

        public void EnterSeat(Transform seat)
        {
            Seated = true;
            onPlatform = false;
            cc.enabled = false;
            transform.SetParent(seat, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            head.localPosition = Vector3.zero;
            seatYaw = 0f;
            pitch = 0f;
            vy = 0f;
            horizontalVel = Vector3.zero;
        }

        public void ExitSeat(Vector3 position, float newYaw)
        {
            Seated = false;
            transform.SetParent(null, true);
            transform.position = position;
            yaw = newYaw;
            pitch = 0f;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            head.localRotation = Quaternion.identity;
            cc.enabled = true;
        }

        public void Teleport(Vector3 position, float newYaw)
        {
            bool wasEnabled = cc.enabled;
            cc.enabled = false;
            transform.position = position;
            yaw = newYaw;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            vy = 0f;
            horizontalVel = Vector3.zero;
            cc.enabled = wasEnabled;
            RememberPlatform();
        }

        public void SetPitch(float value) => pitch = value;
    }
}
