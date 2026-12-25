using UnityEngine;
using UnityEngine.InputSystem;
using RestaurantVirtualTraining.Player;

namespace RestaurantVirtualTraining.Interaction
{
    /// <summary>
    /// 通用第一人称射线交互控制器：从摄像机中心发射射线检测 Interactable Layer 上的 IInteractable，
    /// 刷新交互提示并在按下 E（Player/Interact）时触发交互。
    /// </summary>
    public class InteractionController : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("第一人称摄像机或射线起点（InteractionRayPoint）")]
        [SerializeField] private Transform rayOrigin;

        [Tooltip("第一人称控制器（用于判断鼠标是否处于锁定状态）")]
        [SerializeField] private FirstPersonController playerController;

        [Tooltip("交互提示 UI 控制器")]
        [SerializeField] private InteractionPromptUI promptUI;

        [Tooltip("项目现有的 InputActionAsset（Assets/InputSystem_Actions.inputactions）")]
        [SerializeField] private InputActionAsset inputActions;

        [Header("Raycast Settings")]
        [Tooltip("射线最大交互检测距离 (m)")]
        [SerializeField] private float interactionDistance = 2.5f;

        [Tooltip("可交互物体所在的 LayerMask（建议仅勾选 Interactable）")]
        [SerializeField] private LayerMask interactableLayers = ~0;

        private InputAction _interactAction;
        private IInteractable _currentTarget;
        public System.Predicate<IInteractable> TargetFilter { get; set; }
        private string _lastTargetName;
        private string _lastPromptText;

        /// <summary>当前准星命中的有效可交互目标。</summary>
        public IInteractable CurrentTarget => _currentTarget;

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = GetComponent<FirstPersonController>();
            }

            if (rayOrigin == null)
            {
                Camera cam = GetComponentInChildren<Camera>();
                if (cam != null)
                {
                    Transform rayPoint = cam.transform.Find("InteractionRayPoint");
                    rayOrigin = rayPoint != null ? rayPoint : cam.transform;
                }
            }

            if (promptUI == null)
            {
                promptUI = FindAnyObjectByType<InteractionPromptUI>();
            }

            BindInputActions();
        }

        private void OnEnable()
        {
            _interactAction?.Enable();
        }

        private void OnDisable()
        {
            _interactAction?.Disable();
            ClearTarget();
        }

        private void Update()
        {
            // 鼠标释放或暂停时不进行交互检测，并隐藏提示
            if (playerController != null && !playerController.IsCursorLocked)
            {
                ClearTarget();
                return;
            }

            UpdateTargetRaycast();
            HandleInteractInput();
        }

        private void BindInputActions()
        {
            if (inputActions == null) return;

            InputActionMap playerMap = inputActions.FindActionMap("Player", false);
            if (playerMap == null) return;

            _interactAction = playerMap.FindAction("Interact", false);
        }

        private void UpdateTargetRaycast()
        {
            if (rayOrigin == null)
            {
                ClearTarget();
                return;
            }

            Ray ray = new Ray(rayOrigin.position, rayOrigin.forward);
            RaycastHit[] hits = Physics.RaycastAll(ray, interactionDistance, interactableLayers, QueryTriggerInteraction.Collide);
            if (hits != null && hits.Length > 1)
            {
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            }

            if (hits != null)
            {
                for (int i = 0; i < hits.Length; i++)
                {
                    Collider col = hits[i].collider;
                    if (col == null) continue;
                    // 镜头在角色头部时，CharacterController 会挡住准星射线。
                    if (playerController != null &&
                        (col.transform == playerController.transform || col.transform.IsChildOf(playerController.transform)))
                    {
                        continue;
                    }

                    // 支持 Collider 位于子物体、IInteractable 位于父物体的层级结构
                    IInteractable target = col.GetComponentInParent<IInteractable>();
                    if (target != null)
                    {
                        // 交互区重叠时，未到步骤的触发器不能挡住后方可操作目标。
                        if (TargetFilter != null && !TargetFilter(target)) continue;
                        if (col.isTrigger && !target.CanInteract()) continue;
                        if (_currentTarget != target)
                        {
                            _currentTarget?.OnFocusExit();
                            _currentTarget = target;
                            _currentTarget.OnFocusEnter();
                        }

                        RefreshPrompt(target);
                        return;
                    }

                    // 非交互实体挡住准星则停止，避免隔墙交互。
                    if (!col.isTrigger)
                    {
                        ClearTarget();
                        return;
                    }
                }
            }

            ClearTarget();
        }

        private void HandleInteractInput()
        {
            if (_currentTarget == null) return;

            bool pressed = false;
            if (_interactAction != null)
            {
                pressed = _interactAction.WasPressedThisFrame();
            }
            else if (Keyboard.current != null)
            {
                pressed = Keyboard.current.eKey.wasPressedThisFrame;
            }

            if (pressed && _currentTarget.CanInteract())
            {
                _currentTarget.Interact();
                RefreshPrompt(_currentTarget);
            }
        }

        private void RefreshPrompt(IInteractable target)
        {
            if (promptUI == null) return;

            if (!target.CanInteract())
            {
                promptUI.Hide();
                _lastTargetName = null;
                _lastPromptText = null;
                return;
            }

            string tName = target.GetTargetName();
            string tPrompt = target.GetInteractionPrompt();

            if (tName != _lastTargetName || tPrompt != _lastPromptText)
            {
                _lastTargetName = tName;
                _lastPromptText = tPrompt;
                promptUI.Show(tName, tPrompt);
            }
        }

        private void ClearTarget()
        {
            if (_currentTarget != null || _lastTargetName != null)
            {
                _currentTarget?.OnFocusExit();
                _currentTarget = null;
                _lastTargetName = null;
                _lastPromptText = null;
                promptUI?.Hide();
            }
        }
    }
}
