using UnityEngine;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>
    /// 菜单态启用专用摄像机，训练态交还第一人称摄像机。不改设备与空间。
    /// </summary>
    public class UiMenuCameraRigV2 : MonoBehaviour
    {
        [SerializeField] private Camera menuCamera;
        [SerializeField] private TrainingAppFlowController flow;

        private Camera _playerCamera;
        private bool _playerWasEnabled = true;

        private void Awake()
        {
            if (menuCamera == null) menuCamera = GetComponent<Camera>();
            if (flow == null) flow = FindAnyObjectByType<TrainingAppFlowController>();
        }

        private void OnEnable()
        {
            if (flow != null)
            {
                flow.OnScreenChanged -= HandleScreen;
                flow.OnScreenChanged += HandleScreen;
                HandleScreen(flow.CurrentScreen);
            }
        }

        private void Start()
        {
            if (flow != null) HandleScreen(flow.CurrentScreen);
        }

        private void OnDisable()
        {
            if (flow != null) flow.OnScreenChanged -= HandleScreen;
            RestorePlayer();
        }

        private void HandleScreen(TrainingUiScreen screen)
        {
            bool menuView = screen == TrainingUiScreen.MainMenu
                            || screen == TrainingUiScreen.ModuleSelect
                            || screen == TrainingUiScreen.OrderSelect
                            || screen == TrainingUiScreen.Result
                            || screen == TrainingUiScreen.IngredientKnowledge
                            || screen == TrainingUiScreen.Instructions
                            || screen == TrainingUiScreen.None;
            Apply(menuView);
        }

        private void Apply(bool menuView)
        {
            CachePlayerCamera();
            if (menuCamera != null)
                menuCamera.enabled = menuView;

            if (_playerCamera == null) return;
            if (menuView)
            {
                _playerWasEnabled = _playerCamera.enabled;
                _playerCamera.enabled = false;
            }
            else
            {
                _playerCamera.enabled = true;
            }
        }

        private void CachePlayerCamera()
        {
            if (_playerCamera != null) return;
            var player = FindAnyObjectByType<RestaurantVirtualTraining.Player.FirstPersonController>();
            if (player != null)
                _playerCamera = player.GetComponentInChildren<Camera>(true);
            if (_playerCamera == null)
                _playerCamera = Camera.main;
            if (_playerCamera == menuCamera)
                _playerCamera = null;
        }

        private void RestorePlayer()
        {
            if (_playerCamera != null)
                _playerCamera.enabled = _playerWasEnabled || true;
            if (menuCamera != null)
                menuCamera.enabled = false;
        }
    }
}
