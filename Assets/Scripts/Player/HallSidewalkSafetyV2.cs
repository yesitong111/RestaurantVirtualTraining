using UnityEngine;
using RestaurantVirtualTraining.UI.TrainingApp;

namespace RestaurantVirtualTraining.Player
{
    /// <summary>
    /// 补上前厅靠窗人行道缺失的地面碰撞，并在掉出地面或重新开始时把角色送回安全位置。
    /// 不改场景、不挡正门和店外清运路线。
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class HallSidewalkSafetyV2 : MonoBehaviour
    {
        const float FallY = -1.0f;
        const float SafeMinY = -0.15f;

        FirstPersonController _player;
        CharacterController _controller;
        TrainingAppFlowController _flow;
        Vector3 _spawnPosition;
        Quaternion _spawnRotation;
        Vector3 _lastSafePosition;
        Quaternion _lastSafeRotation;
        bool _ready;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<HallSidewalkSafetyV2>() != null) return;
            if (FindAnyObjectByType<FirstPersonController>() == null) return;
            if (GameObject.Find("Sidewalk_Near") == null) return;

            var go = new GameObject("HallSidewalkSafetyV2");
            go.AddComponent<HallSidewalkSafetyV2>();
        }

        void Start()
        {
            _player = FindAnyObjectByType<FirstPersonController>();
            if (_player == null)
            {
                enabled = false;
                return;
            }

            _controller = _player.GetComponent<CharacterController>();
            _spawnPosition = _player.transform.position;
            _spawnRotation = _player.transform.rotation;
            _lastSafePosition = _spawnPosition;
            _lastSafeRotation = _spawnRotation;

            EnsureSidewalkCollider();
            EnsureSidewalkEdgeWalls();

            _flow = FindAnyObjectByType<TrainingAppFlowController>();
            if (_flow != null)
            {
                _flow.OnSessionRestarting += RestoreSpawn;
                _flow.OnSessionStarted += RestoreSpawn;
            }

            _ready = true;
        }

        void OnDestroy()
        {
            if (_flow == null) return;
            _flow.OnSessionRestarting -= RestoreSpawn;
            _flow.OnSessionStarted -= RestoreSpawn;
        }

        void LateUpdate()
        {
            if (!_ready || _player == null) return;

            Vector3 pos = _player.transform.position;
            if (pos.y < FallY)
            {
                Warp(_lastSafePosition, _lastSafeRotation);
                return;
            }

            bool grounded = _controller != null && _controller.isGrounded;
            if (grounded && pos.y >= SafeMinY)
            {
                _lastSafePosition = pos;
                _lastSafeRotation = _player.transform.rotation;
            }
        }

        void RestoreSpawn()
        {
            Warp(_spawnPosition, _spawnRotation);
            _lastSafePosition = _spawnPosition;
            _lastSafeRotation = _spawnRotation;
        }

        void Warp(Vector3 position, Quaternion rotation)
        {
            if (_player == null) return;
            _player.WarpTo(position, rotation);
        }

        static void EnsureSidewalkCollider()
        {
            if (GameObject.Find("Sidewalk_Near_WalkColliderV2") != null) return;

            var sidewalk = GameObject.Find("Sidewalk_Near");
            if (sidewalk == null) return;

            var renderer = sidewalk.GetComponent<Renderer>();
            if (renderer == null) return;

            Bounds bounds = renderer.bounds;
            var go = new GameObject("Sidewalk_Near_WalkColliderV2");
            go.layer = sidewalk.layer;
            float top = bounds.max.y;
            float height = Mathf.Max(bounds.size.y, 0.08f);
            go.transform.position = new Vector3(bounds.center.x, top - height * 0.5f, bounds.center.z);
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(bounds.size.x, height, bounds.size.z);
        }

        static void EnsureSidewalkEdgeWalls()
        {
            CreateWall("HallSidewalkEdgeL_V2", new Vector3(-3.50f, 1.10f, -9.435f), new Vector3(0.20f, 2.20f, 1.90f));
            CreateWall("HallSidewalkEdgeR_V2", new Vector3(5.90f, 1.10f, -9.435f), new Vector3(0.20f, 2.20f, 1.90f));
        }

        static void CreateWall(string name, Vector3 position, Vector3 size)
        {
            if (GameObject.Find(name) != null) return;

            var go = new GameObject(name);
            go.transform.position = position;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
        }
    }
}
