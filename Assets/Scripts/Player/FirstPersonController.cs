using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RestaurantVirtualTraining.Player
{
    /// <summary>
    /// 商业餐厅模拟手感的第一人称控制器：镜头朝向决定 WASD，鼠标锁定观察，
    /// 俯仰限位；菜单/暂停时释放鼠标并停住视角。不改 Time.timeScale。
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
        [Tooltip("店内步行速度 (m/s)")]
        [SerializeField] private float walkSpeed = 3.2f;

        [Tooltip("按住 Shift 时的加速移动速度 (m/s)")]
        [SerializeField] private float sprintSpeed = 5.0f;

        [Tooltip("重力加速度 (m/s^2)")]
        [SerializeField] private float gravity = -18.0f;

        [Header("Look Settings")]
        [Tooltip("鼠标视角灵敏度（Pointer delta 像素）")]
        [SerializeField] private float mouseSensitivity = 0.10f;

        [Tooltip("俯仰角下限（度）")]
        [SerializeField] private float minPitch = -80.0f;

        [Tooltip("俯仰角上限（度）")]
        [SerializeField] private float maxPitch = 80.0f;

        [Tooltip("眼睛高度（米），Play 时把镜头收回角色头部")]
        [SerializeField] private float eyeHeight = 1.60f;

        [Header("Camera Collision")]
        [Tooltip("镜头碰撞球半径，防止窗框和柜台钻进镜头")]
        [SerializeField] private float cameraClipRadius = 0.18f;

        [Tooltip("镜头被挡住时最多后拉距离（米）")]
        [SerializeField] private float cameraClipMaxPull = 0.42f;

        [Header("Cursor Settings")]
        [Tooltip("启动时是否自动锁定鼠标")]
        [SerializeField] private bool lockCursorOnStart = true;

        private CharacterController _controller;
        private Camera _playerCamera;
        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _sprintAction;
        private readonly Collider[] _clipHits = new Collider[24];

        private float _pitch;
        private float _verticalVelocity;
        private bool _isCursorLocked;
        private bool _gameplayEnabled = true;
        private int _suppressLookFrames;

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

            RecenterCameraRig();
            CachePlayerCamera();

            if (cameraPivot != null)
            {
                float initialX = cameraPivot.localEulerAngles.x;
                if (initialX > 180f) initialX -= 360f;
                _pitch = Mathf.Clamp(initialX, minPitch, maxPitch);
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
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
            RecenterCameraRig();
            CachePlayerCamera();
            SetCursorLock(lockCursorOnStart && _gameplayEnabled);
        }

        private void LateUpdate()
        {
            RecenterCameraRig();
            ResolveCameraClip();
        }

        private void Update()
        {
            if (!_gameplayEnabled)
            {
                ApplyGravityOnly();
                EnforceCursorForUi();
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
            {
                SetCursorLock(false);
                _suppressLookFrames = 0;
            }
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

        private void RecenterCameraRig()
        {
            if (cameraPivot == null) return;

            // 镜头必须在角色头部：偏移会让 WASD 与视线脱节，并造成绕角色公转。
            cameraPivot.localPosition = new Vector3(0f, eyeHeight, 0f);
            Vector3 localEuler = cameraPivot.localEulerAngles;
            cameraPivot.localRotation = Quaternion.Euler(localEuler.x > 180f ? localEuler.x - 360f : localEuler.x, 0f, 0f);
        }

        private void CachePlayerCamera()
        {
            if (cameraPivot == null) return;
            _playerCamera = cameraPivot.GetComponent<Camera>();
            if (_playerCamera == null) return;
            _playerCamera.nearClipPlane = 0.05f;
        }

        private void ResolveCameraClip()
        {
            if (cameraPivot == null) return;

            Vector3 head = transform.position + Vector3.up * eyeHeight;
            cameraPivot.position = head;
            if (!CameraOverlapsBlocker(head)) return;

            Vector3 back = -cameraPivot.forward;
            back.y = 0f;
            if (back.sqrMagnitude < 0.0001f) back = -transform.forward;
            back.Normalize();

            const int steps = 10;
            for (int i = 1; i <= steps; i++)
            {
                float pull = cameraClipMaxPull * (i / (float)steps);
                Vector3 candidate = head + back * pull;
                if (!CameraOverlapsBlocker(candidate))
                {
                    cameraPivot.position = candidate;
                    return;
                }
            }

            cameraPivot.position = head + back * cameraClipMaxPull;
        }

        private bool CameraOverlapsBlocker(Vector3 worldPos)
        {
            int count = Physics.OverlapSphereNonAlloc(
                worldPos,
                cameraClipRadius,
                _clipHits,
                ~0,
                QueryTriggerInteraction.Collide);

            for (int i = 0; i < count; i++)
            {
                Collider hit = _clipHits[i];
                if (hit == null) continue;
                if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
                if (IsFloorCollider(hit)) continue;
                if (hit.isTrigger && hit.GetComponent<CameraClipVolume>() == null) continue;
                return true;
            }

            return false;
        }

        private static bool IsFloorCollider(Collider hit)
        {
            string n = hit.name;
            return n.IndexOf("Floor", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Ground", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Pave", System.StringComparison.OrdinalIgnoreCase) >= 0;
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

            if (_suppressLookFrames > 0)
            {
                _suppressLookFrames--;
                return;
            }

            Vector2 lookDelta = ReadLookDelta();
            if (lookDelta.sqrMagnitude < 0.0001f) return;

            float yawDelta = lookDelta.x * mouseSensitivity;
            float pitchDelta = lookDelta.y * mouseSensitivity;

            transform.Rotate(Vector3.up, yawDelta, Space.World);

            // Pointer delta Y 向上为正；相机 local X 增大为低头，故取减号，俯仰不反转。
            _pitch = Mathf.Clamp(_pitch - pitchDelta, minPitch, maxPitch);
            cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        private Vector2 ReadLookDelta()
        {
            if (_lookAction != null)
            {
                return _lookAction.ReadValue<Vector2>();
            }

            if (Mouse.current != null)
            {
                return Mouse.current.delta.ReadValue();
            }

            return Vector2.zero;
        }

        private void HandleMovement()
        {
            if (_controller == null) return;

            Vector2 moveInput = ReadMoveInput();
            bool isSprinting = ReadSprintInput();
            float speed = isSprinting ? sprintSpeed : walkSpeed;

            GetPlanarLookAxes(out Vector3 planarForward, out Vector3 planarRight);
            Vector3 horizontalMove = planarRight * moveInput.x + planarForward * moveInput.y;
            if (horizontalMove.sqrMagnitude > 1f)
            {
                horizontalMove.Normalize();
            }

            UpdateVerticalVelocity();

            Vector3 velocity = horizontalMove * speed + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);
        }

        private void GetPlanarLookAxes(out Vector3 planarForward, out Vector3 planarRight)
        {
            Transform look = cameraPivot != null ? cameraPivot : transform;
            planarForward = look.forward;
            planarForward.y = 0f;
            if (planarForward.sqrMagnitude < 0.0001f)
            {
                planarForward = transform.forward;
                planarForward.y = 0f;
            }
            planarForward.Normalize();

            planarRight = look.right;
            planarRight.y = 0f;
            if (planarRight.sqrMagnitude < 0.0001f)
            {
                planarRight = transform.right;
                planarRight.y = 0f;
            }
            planarRight.Normalize();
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

        private void EnforceCursorForUi()
        {
            if (_isCursorLocked || Cursor.lockState != CursorLockMode.None || !Cursor.visible)
            {
                SetCursorLock(false);
            }
        }

        /// <summary>把角色放到指定位置并清掉下落速度，供重新开始和掉出地面后复位。</summary>
        public void WarpTo(Vector3 worldPosition, Quaternion worldRotation)
        {
            if (_controller == null)
            {
                _controller = GetComponent<CharacterController>();
            }

            bool wasEnabled = _controller != null && _controller.enabled;
            if (_controller != null)
            {
                _controller.enabled = false;
            }

            transform.SetPositionAndRotation(worldPosition, worldRotation);
            if (_controller != null)
            {
                _controller.enabled = wasEnabled;
            }

            _verticalVelocity = -2.0f;
        }

        /// <summary>设置鼠标锁定状态并通知 UI。</summary>
        public void SetCursorLock(bool locked)
        {
            if (locked && !_gameplayEnabled)
            {
                locked = false;
            }

            bool becameLocked = locked && !_isCursorLocked;
            _isCursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
            if (becameLocked)
            {
                _suppressLookFrames = 3;
            }
            OnCursorLockChanged?.Invoke(_isCursorLocked);
        }
    }
}
