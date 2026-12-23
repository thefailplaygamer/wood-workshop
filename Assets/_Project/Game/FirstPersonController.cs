using UnityEngine;

namespace WoodWorkshop.Game
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        public Transform Head;
        public float WalkSpeed = 3.4f;
        public float RunSpeed = 5.8f;
        public float JumpSpeed = 4.2f;
        public float Gravity = -18f;
        public float MouseSensitivity = 2.4f;
        public bool Inverted;

        /// <summary>Pulled down while carrying something heavy.</summary>
        public float SpeedFactor = 1f;
        /// <summary>Set by a heavy load: no jumping with a log on the shoulder.</summary>
        public bool CanJump = true;

        /// <summary>The body that is seen, if there is one. Posed from how far it has walked.</summary>
        public Figure Body;

        /// <summary>How far apart the steps are, in metres walked.</summary>
        public float Stride = 1.9f;

        CharacterController _body;
        float _pitch;
        float _vertical;
        bool _cursorLocked;
        float _walked;
        float _stepped;
        bool _wasGrounded = true;
        PlayerCarry _hands;

        void Awake()
        {
            _body = GetComponent<CharacterController>();
            SetCursor(true);
        }

        void OnDestroy() => SetCursor(false);

        void Update()
        {
            bool blocked = InputGate.Blocked;
            bool wantLocked = !InputGate.CursorFree;
            if (wantLocked != _cursorLocked) SetCursor(wantLocked);

            if (!blocked) Look();
            Move(blocked);

            // How far the body has come. The legs and the boots both go by this and not by
            // the clock, so both keep up when the speed changes.
            var flat = new Vector2(_body.velocity.x, _body.velocity.z);
            _walked += flat.magnitude * Time.deltaTime;

            Pose();
            Steps(flat.magnitude);
        }

        /// <summary>
        /// Legs that swing while walking. The distance covered drives it, so the step keeps
        /// up with the speed instead of running on a clock of its own.
        /// </summary>
        void Pose()
        {
            if (Body == null) return;

            if (_hands == null) _hands = GetComponent<PlayerCarry>();
            bool carrying = _hands != null && _hands.IsCarrying;

            Body.Pose(_walked, carrying, false, Time.time);
        }

        /// <summary>
        /// A step every so many metres walked, so it keeps up with the legs instead of
        /// running on a clock. What it sounds like depends on what is under the boot: the
        /// concrete of the hall or the grass outside.
        /// </summary>
        void Steps(float speed)
        {
            if (!_body.isGrounded)
            {
                _wasGrounded = false;
                return;
            }

            // Landing is a step of its own, and a loud one.
            if (!_wasGrounded)
            {
                _wasGrounded = true;
                _stepped = _walked;
                Fall(0.8f);
                return;
            }

            // Standing still still moves the walked distance along a hair, so there is a floor
            // under this.
            if (speed < 0.6f)
            {
                _stepped = _walked;
                return;
            }

            float stride = speed > WalkSpeed * 1.15f ? Stride * 1.25f : Stride;
            if (_walked - _stepped < stride) return;

            _stepped = _walked;
            Fall(speed > WalkSpeed * 1.15f ? 0.62f : 0.42f);
        }

        /// <summary>One boot down, wherever it lands.</summary>
        void Fall(float loudness)
        {
            var at = transform.position;
            bool indoors = Mathf.Abs(at.x) < WorldBuilder.HallHalf &&
                           Mathf.Abs(at.z) < WorldBuilder.HallHalf;

            Sounds.Here(indoors ? Sounds.StepFloor : Sounds.Step, at,
                        loudness, Random.Range(0.9f, 1.1f));
        }

        void Look()
        {
            float yaw = Input.GetAxisRaw("Mouse X") * MouseSensitivity;
            float pitch = Input.GetAxisRaw("Mouse Y") * MouseSensitivity * (Inverted ? -1f : 1f);

            transform.Rotate(0f, yaw, 0f);
            _pitch = Mathf.Clamp(_pitch - pitch, -89f, 89f);
            if (Head != null) Head.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        void Move(bool blocked)
        {
            Vector3 wish = Vector3.zero;
            bool running = false;

            if (!blocked)
            {
                wish = transform.right * Keys.Sideways + transform.forward * Keys.Forward;
                if (wish.sqrMagnitude > 1f) wish.Normalize();
                running = Input.GetKey(Keys.Run) || Input.GetKey(KeyCode.RightShift);
            }

            float speed = (running ? RunSpeed : WalkSpeed) * SpeedFactor;

            if (_body.isGrounded)
            {
                _vertical = -1f;
                if (!blocked && CanJump && Input.GetKeyDown(Keys.Jump)) _vertical = JumpSpeed;
            }
            else
            {
                _vertical += Gravity * Time.deltaTime;
            }

            Vector3 motion = wish * speed;
            motion.y = _vertical;
            _body.Move(motion * Time.deltaTime);
        }

        void SetCursor(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
