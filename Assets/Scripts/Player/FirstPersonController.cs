using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RestaurantVirtualTraining.Player
{
    /// <summary>
    /// 职业仿真培训用第一人称玩家控制器（基于 CharacterController 与 Unity New Input System）。
    /// 支持 WASD 移动、Shift 可选加速、鼠标视角旋转、重力贴地以及 ESC 释放/点击锁定鼠标。
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("第一人称摄像机节点（建议高度 1.65m）")]
        [SerializeField] private Transform cameraPivot;

        [Tooltip("项目现有的 InputActionAsset（如 Assets/InputSystem_Actions.inputactions）")]
        [SerializeField] private InputActionAsset inputActions;

        [Header("Movement Settings")]
        [Tooltip("厨房场景自然步行速度 (m/s)")]
        [SerializeField] private float walkSpeed = 2.4f;

        [Tooltip("按住 Shift 时的加速移动速度 (m/s)")]
        [SerializeField] private float sprintSpeed = 3.8f;

        [Tooltip("重力加速度 (m/s^2)")]
        [SerializeField] private float gravity = -18.0f;

        [Header("Look Settings")]
        [Tooltip("鼠标视角灵敏度")]
        [SerializeField] private float mouseSensitivity = 0.12f;

        [Tooltip("俯仰角下限（度）")]
        [SerializeField] private float minPitch = -80.0f;

        [Tooltip("俯仰角上限（度）")]
        [SerializeField] private float maxPitch = 80.0f;

        [Header("Cursor Settings")]
        [Tooltip("启动时是否自动锁定鼠标")]
        [SerializeField] private bool lockCursorOnStart = true;

        private CharacterController _controller;
        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _sprintAction;

        private float _pitch;
        private float _verticalVelocity;
        private bool _isCursorLocked;
        private bool _gameplayEnabled = true;

        /// <summary>当前鼠标是否处于锁定观察状态。</summary>
        public bool IsCursorLocked => _isCursorLocked;

        /// <summary>培训菜单打开时关闭，避免点击重新锁定鼠标。</summary>
        public bool GameplayEnabled => _gameplayEnabled;

        /// <summary>鼠标锁定状态变化事件（true = 锁定中，false = 已释放）。</summary>
        public event Action<bool> OnCursorLockChanged;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();

            if (cameraPivot == null)
            {
                Camera childCam = GetComponentInChildren<Camera>();
                if (childCam != null)
                {
                    cameraPivot = childCam.transform;
                }
            }

            if (cameraPivot != null)
            {
                float initialX = cameraPivot.localEulerAngles.x;
                if (initialX > 180f) initialX -= 360f;
                _pitch = Mathf.Clamp(initialX, minPitch, maxPitch);
            }

            BindInputActions();
        }

        private void OnEnable()
        {
            _moveAction?.Enable();
            _lookAction?.Enable();
            _sprintAction?.Enable();
        }

        private void OnDisable()
        {
            _moveAction?.Disable();
            _lookAction?.Disable();
            _sprintAction?.Disable();
        }

        private void Start()
        {
            SetCursorLock(lockCursorOnStart);
        }

        private void Update()
        {
            if (!_gameplayEnabled)
            {
                ApplyGravityOnly();
                return;
            }

            HandleCursorToggle();

            if (_isCursorLocked)
            {
                HandleLook();
                HandleMovement();
            }
            else
            {
                ApplyGravityOnly();
            }
        }

        /// <summary>
        /// 培训 UGUI 菜单/暂停时关闭玩法输入；不改 Time.timeScale，避免打断 AutoTest。
        /// </summary>
        public void SetGameplayEnabled(bool enabled)
        {
            _gameplayEnabled = enabled;
            if (!enabled)
                SetCursorLock(false);
        }

        public void SetLockCursorOnStart(bool lockOnStart)
        {
            lockCursorOnStart = lockOnStart;
        }

        private void BindInputActions()
        {
            if (inputActions == null) return;

            InputActionMap playerMap = inputActions.FindActionMap("Player", false);
            if (playerMap == null) return;

            _moveAction = playerMap.FindAction("Move", false);
            _lookAction = playerMap.FindAction("Look", false);
            _sprintAction = playerMap.FindAction("Sprint", false);
        }

        private void HandleCursorToggle()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (kb != null && kb.escapeKey.wasPressedThisFrame && _isCursorLocked)
            {
                SetCursorLock(false);
                return;
            }

            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !_isCursorLocked)
            {
                SetCursorLock(true);
            }
        }

        private void HandleLook()
        {
            if (cameraPivot == null) return;

            Vector2 lookDelta = Vector2.zero;
            if (_lookAction != null)
            {
                lookDelta = _lookAction.ReadValue<Vector2>();
            }
            else if (Mouse.current != null)
            {
                lookDelta = Mouse.current.delta.ReadValue();
            }

            float yawDelta = lookDelta.x * mouseSensitivity;
            float pitchDelta = lookDelta.y * mouseSensitivity;

            transform.Rotate(Vector3.up, yawDelta, Space.Self);

            _pitch = Mathf.Clamp(_pitch - pitchDelta, minPitch, maxPitch);
            cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        private void HandleMovement()
        {
            if (_controller == null) return;

            Vector2 moveInput = ReadMoveInput();
            bool isSprinting = ReadSprintInput();
            float speed = isSprinting ? sprintSpeed : walkSpeed;

            Vector3 horizontalMove = (transform.right * moveInput.x + transform.forward * moveInput.y);
            if (horizontalMove.sqrMagnitude > 1f)
            {
                horizontalMove.Normalize();
            }

            UpdateVerticalVelocity();

            Vector3 velocity = horizontalMove * speed + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);
        }

        private void ApplyGravityOnly()
        {
            if (_controller == null) return;

            UpdateVerticalVelocity();
            _controller.Move(Vector3.up * (_verticalVelocity * Time.deltaTime));
        }

        private void UpdateVerticalVelocity()
        {
            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2.0f;
            }
            else
            {
                _verticalVelocity += gravity * Time.deltaTime;
            }
        }

        private Vector2 ReadMoveInput()
        {
            if (_moveAction != null)
            {
                return _moveAction.ReadValue<Vector2>();
            }

            Keyboard kb = Keyboard.current;
            if (kb == null) return Vector2.zero;

            float x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
            float y = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
            return new Vector2(x, y);
        }

        private bool ReadSprintInput()
        {
            if (_sprintAction != null)
            {
                return _sprintAction.IsPressed();
            }

            Keyboard kb = Keyboard.current;
            return kb != null && kb.leftShiftKey.isPressed;
        }

        /// <summary>设置鼠标锁定状态并通知 UI。</summary>
        public void SetCursorLock(bool locked)
        {
            _isCursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
            OnCursorLockChanged?.Invoke(_isCursorLocked);
        }
    }
}
