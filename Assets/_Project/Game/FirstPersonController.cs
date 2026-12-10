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

        /// <summary>Pulled down while carrying something heavy.</summary>
        public float SpeedFactor = 1f;
        /// <summary>Set by a heavy load: no jumping with a log on the shoulder.</summary>
        public bool CanJump = true;

        /// <summary>The body that is seen, if there is one. Posed from how far it has walked.</summary>
        public Figure Body;

        CharacterController _body;
        float _pitch;
        float _vertical;
        bool _cursorLocked;
        float _walked;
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
            Pose();
        }

        /// <summary>
        /// Legs that swing while walking. The distance covered drives it, so the step keeps
        /// up with the speed instead of running on a clock of its own.
        /// </summary>
        void Pose()
        {
            if (Body == null) return;

            var flat = new Vector2(_body.velocity.x, _body.velocity.z);
            _walked += flat.magnitude * Time.deltaTime;

            if (_hands == null) _hands = GetComponent<PlayerCarry>();
            bool carrying = _hands != null && _hands.IsCarrying;

            Body.Pose(_walked, carrying, false, Time.time);
        }

        void Look()
        {
            float yaw = Input.GetAxisRaw("Mouse X") * MouseSensitivity;
            float pitch = Input.GetAxisRaw("Mouse Y") * MouseSensitivity;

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
                running = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            }

            float speed = (running ? RunSpeed : WalkSpeed) * SpeedFactor;

            if (_body.isGrounded)
            {
                _vertical = -1f;
                if (!blocked && CanJump && Input.GetKeyDown(KeyCode.Space)) _vertical = JumpSpeed;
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
