using System.Collections.Generic;
using System.Text;
using TheLastCall.AI;
using TheLastCall.Interaction;
using TheLastCall.Player;
using TheLastCall.Story;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace TheLastCall.Core
{
    public class DebugOverlay : MonoBehaviour
    {
        public static bool GodMode { get; private set; }

        private const int MaxRecentMessages = 8;

        private InputActionMap _inputActions;
        private InputAction _toggleAction;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private InputAction _toggleEntityAction;
        private InputAction _teleportEntityAction;
        private InputAction _godModeAction;
#endif
        private Inventory _inventory;
        private HidingController _hidingController;

        private readonly StringBuilder _builder = new StringBuilder(512);
        private readonly Queue<string> _recentMessages = new Queue<string>(MaxRecentMessages);
        private readonly object _logLock = new object();

        private bool _isVisible;
        private float _smoothedFps;

        private GUIStyle _boxStyle;
        private GUIStyle _textStyle;

        private void Awake()
        {
            _inventory = GetComponent<Inventory>();
            _hidingController = GetComponent<HidingController>();

            _inputActions = new InputActionMap("DebugOverlay");
            _toggleAction = _inputActions.AddAction("Toggle", InputActionType.Button);
            _toggleAction.AddBinding("<Keyboard>/f1");

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _toggleEntityAction = _inputActions.AddAction("ToggleEntity", InputActionType.Button);
            _toggleEntityAction.AddBinding("<Keyboard>/f9");

            _teleportEntityAction = _inputActions.AddAction("TeleportEntity", InputActionType.Button);
            _teleportEntityAction.AddBinding("<Keyboard>/f10");

            _godModeAction = _inputActions.AddAction("GodMode", InputActionType.Button);
            _godModeAction.AddBinding("<Keyboard>/f11");
#endif
        }

        private void OnEnable()
        {
            _inputActions?.Enable();
            Application.logMessageReceived += HandleLogMessage;
        }

        private void OnDisable()
        {
            _inputActions?.Disable();
            Application.logMessageReceived -= HandleLogMessage;
        }

        private void OnDestroy()
        {
            _inputActions?.Dispose();
        }

        private void HandleLogMessage(string condition, string stackTrace, LogType type)
        {
            if (string.IsNullOrEmpty(condition))
            {
                return;
            }

            if (!condition.StartsWith("[EventDirector]") &&
                !condition.StartsWith("[Trigger]") &&
                !condition.StartsWith("[Entity]") &&
                !condition.StartsWith("[Checkpoint]"))
            {
                return;
            }

            lock (_logLock)
            {
                if (_recentMessages.Count >= MaxRecentMessages)
                {
                    _recentMessages.Dequeue();
                }

                _recentMessages.Enqueue(condition);
            }
        }

        private void Update()
        {
            if (Time.unscaledDeltaTime > 0.0f)
            {
                float instantFps = 1.0f / Time.unscaledDeltaTime;
                _smoothedFps = _smoothedFps <= 0.0f
                    ? instantFps
                    : Mathf.Lerp(_smoothedFps, instantFps, 0.1f);
            }

            if (_toggleAction.WasPressedThisFrame())
            {
                _isVisible = !_isVisible;
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_toggleEntityAction.WasPressedThisFrame())
            {
                StalkerEntity entity = StalkerEntity.Active;
                if (entity != null)
                {
                    if (entity.State == EntityState.Dormant) entity.Activate();
                    else entity.Deactivate();
                }
            }
            else if (_teleportEntityAction.WasPressedThisFrame())
            {
                StalkerEntity entity = StalkerEntity.Active;
                if (entity != null)
                {
                    Vector3 desired = transform.position + (transform.forward * 8.0f);
                    if (NavMesh.SamplePosition(desired, out NavMeshHit hit, 5.0f, NavMesh.AllAreas))
                    {
                        entity.Teleport(hit.position);
                    }
                    else
                    {
                        entity.Teleport(desired);
                    }
                    entity.ForceInvestigate(transform.position);
                }
            }
            else if (_godModeAction.WasPressedThisFrame())
            {
                GodMode = !GodMode;
                Debug.Log($"[Entity] God mode: {(GodMode ? "ON" : "OFF")}");
            }
#endif
        }

        private void OnGUI()
        {
            if (!_isVisible)
            {
                return;
            }

            EnsureStyles();

            _builder.Clear();
            _builder.Append("FPS: ").AppendLine(Mathf.RoundToInt(_smoothedFps).ToString());
            _builder.AppendLine();

            _builder.AppendLine("StoryState Flags:");
            if (StoryState.Instance != null)
            {
                IReadOnlyCollection<string> flags = StoryState.Instance.GetAllFlags();
                if (flags.Count == 0)
                {
                    _builder.AppendLine("  (none)");
                }
                else
                {
                    foreach (string flag in flags)
                    {
                        _builder.Append("  - ").AppendLine(flag);
                    }
                }
            }
            else
            {
                _builder.AppendLine("  (StoryState not initialized)");
            }

            _builder.AppendLine();
            _builder.AppendLine("Inventory:");
            if (_inventory != null)
            {
                IReadOnlyList<ItemData> items = _inventory.Items;
                if (items.Count == 0)
                {
                    _builder.AppendLine("  (empty)");
                }
                else
                {
                    for (int i = 0; i < items.Count; i++)
                    {
                        _builder.Append("  - ").AppendLine(items[i] != null ? items[i].DisplayName : "(null)");
                    }
                }
            }
            else
            {
                _builder.AppendLine("  (no Inventory component)");
            }

            _builder.AppendLine();
            _builder.AppendLine("Survival Debug:");
            StalkerEntity activeEntity = StalkerEntity.Active;
            if (activeEntity != null)
            {
                _builder.Append("  Entity: ").Append(activeEntity.State)
                    .Append(" | Aware: ").Append(Mathf.RoundToInt(activeEntity.Awareness * 100.0f)).Append("%")
                    .Append(" | Dist: ").Append(activeEntity.DistanceToPlayer.ToString("0.1")).AppendLine(" m");
            }
            else
            {
                _builder.AppendLine("  Entity: (none)");
            }
            _builder.Append("  Tension: ").Append(Mathf.RoundToInt(TensionSystem.Tension * 100.0f)).Append("%")
                .Append(" | Hidden: ").Append(_hidingController != null && _hidingController.IsHidden)
                .Append(" | GodMode: ").AppendLine(GodMode.ToString());

            _builder.AppendLine();
            _builder.AppendLine("Recent Events:");
            lock (_logLock)
            {
                if (_recentMessages.Count == 0)
                {
                    _builder.AppendLine("  (none)");
                }
                else
                {
                    foreach (string msg in _recentMessages)
                    {
                        _builder.Append("  ").AppendLine(msg);
                    }
                }
            }

            string text = _builder.ToString();
            Vector2 size = _textStyle.CalcSize(new GUIContent(text));
            float padding = 10.0f;
            Rect rect = new Rect(10.0f, 10.0f, Mathf.Max(260.0f, size.x + (padding * 2.0f)), size.y + (padding * 2.0f));

            GUI.Box(rect, GUIContent.none, _boxStyle);
            Rect labelRect = new Rect(rect.x + padding, rect.y + padding, rect.width - (padding * 2.0f), rect.height - (padding * 2.0f));
            GUI.Label(labelRect, text, _textStyle);
        }

        private void EnsureStyles()
        {
            if (_boxStyle == null)
            {
                Texture2D bgTex = new Texture2D(1, 1);
                bgTex.SetPixel(0, 0, new Color(0.0f, 0.0f, 0.0f, 0.72f));
                bgTex.Apply();

                _boxStyle = new GUIStyle(GUI.skin.box);
                _boxStyle.normal.background = bgTex;
            }

            if (_textStyle == null)
            {
                _textStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    alignment = TextAnchor.UpperLeft,
                    wordWrap = false
                };
                _textStyle.normal.textColor = new Color(0.92f, 0.96f, 0.92f, 1.0f);
            }
        }
    }
}
