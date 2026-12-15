using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace MezhduParami
{
    public interface IPlayerInputGate { bool InputBlocked { get; } }

    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        public PrototypeUI UI;
        public MonoBehaviour InputGate;
        public SpriteRenderer Shirt;
        public Animator WalkAnimator;
        [SerializeField] private float speed = 3f;
        private Rigidbody2D body;
        private SortingGroup sortingGroup;
        private Vector2 movement;
        private bool walking;
        private int currentState = Down;
        private static readonly int Down = Animator.StringToHash("Base Layer.walk_front_clip");
        private static readonly int Up = Animator.StringToHash("Base Layer.walk_back_clip");
        private static readonly int Left = Animator.StringToHash("Base Layer.walk_left_clip");
        private static readonly int Right = Animator.StringToHash("Base Layer.walk_right_clip");
        public float Speed => speed;
        private bool IsBlocked => InputGate is IPlayerInputGate gate ? gate.InputBlocked : UI == null || UI.InputBlocked;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            sortingGroup = GetComponent<SortingGroup>();
        }

        public static Vector2 NormalizeInput(Vector2 input) => Vector2.ClampMagnitude(input, 1f);

        private void Update()
        {
            movement = Vector2.zero;
            var keyboard = Keyboard.current;
            if (keyboard == null || IsBlocked) return;
            float x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0)
                - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
            float y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0)
                - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
            movement = NormalizeInput(new Vector2(x, y));
        }

        private void FixedUpdate()
        {
            body.linearVelocity = !IsBlocked ? movement * speed : Vector2.zero;
        }

        private void LateUpdate()
        {
            if (sortingGroup != null) sortingGroup.sortingOrder = Mathf.RoundToInt(-transform.position.y * 16);
            if (WalkAnimator == null) return;
            bool moving = !IsBlocked && movement.sqrMagnitude > 0f && body.linearVelocity.sqrMagnitude > 0.01f;
            if (moving)
            {
                int next = Mathf.Abs(movement.y) >= Mathf.Abs(movement.x)
                    ? (movement.y > 0 ? Up : Down) : (movement.x > 0 ? Right : Left);
                if (!walking || next != currentState)
                {
                    currentState = next;
                    PlayFacing();
                }
            }
            else if (walking) PlayFacing();
            WalkAnimator.speed = moving ? 1f : 0f;
            walking = moving;
        }

        public string Facing => currentState == Up ? "up" : currentState == Left ? "left"
            : currentState == Right ? "right" : "down";

        public void ResetFacing(string facing = "down")
        {
            currentState = facing == "up" ? Up : facing == "left" ? Left : facing == "right" ? Right : Down;
            walking = false;
            if (WalkAnimator == null) return;
            PlayFacing();
            WalkAnimator.speed = 0f;
            WalkAnimator.Update(0f);
        }

        private void PlayFacing()
        {
            // Legacy scenes can still use their single-state controller until upgraded.
            WalkAnimator.Play(WalkAnimator.HasState(0, currentState) ? currentState : 0, 0, 0f);
        }

        private void OnDisable()
        {
            movement = Vector2.zero;
            if (body != null) body.linearVelocity = Vector2.zero;
        }
    }
}
