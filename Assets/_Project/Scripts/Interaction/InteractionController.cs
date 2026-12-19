using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLastCall.Interaction
{
    public class InteractionController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform rayOrigin;

        [Header("Raycast")]
        [SerializeField] private float range = 2.5f;
        [SerializeField] private LayerMask interactMask = ~0;

        [Header("HUD")]
        [SerializeField] private float crosshairHeightFraction = 0.007f;
        [SerializeField] private float minCrosshairSize = 4.0f;
        [Range(0.0f, 1.0f)]
        [SerializeField] private float crosshairAlpha = 0.85f;
        [SerializeField] private float promptOffsetY = 24.0f;
        [SerializeField] private int promptFontSize = 18;

        public IInteractable CurrentTarget { get; private set; }

        private const int CrosshairTextureSize = 32;

        private readonly RaycastHit[] _raycastHits = new RaycastHit[16];

        private InputActionMap _inputActions;
        private InputAction _interactAction;
        private Texture2D _crosshairTexture;
        private GUIStyle _promptStyle;
        private GUIStyle _promptShadowStyle;

        private void Awake()
        {
            if (rayOrigin == null)
            {
                Debug.LogError(
                    $"{nameof(InteractionController)} on '{name}' requires rayOrigin to be assigned. Disabling component.",
                    this);
                enabled = false;
                return;
            }

            _inputActions = new InputActionMap("Interaction");
            _interactAction = _inputActions.AddAction("Interact", InputActionType.Button);
            _interactAction.AddBinding("<Keyboard>/e");
            _interactAction.AddBinding("<Gamepad>/buttonSouth");
        }

        private void OnEnable()
        {
            _inputActions?.Enable();
        }

        private void OnDisable()
        {
            _inputActions?.Disable();
            CurrentTarget = null;
        }

        private void OnDestroy()
        {
            _inputActions?.Dispose();

            if (_crosshairTexture != null)
            {
                Destroy(_crosshairTexture);
                _crosshairTexture = null;
            }
        }

        private void Update()
        {
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                CurrentTarget = null;
                return;
            }

            CurrentTarget = FindTarget();

            if (CurrentTarget != null && CurrentTarget.CanInteract && _interactAction.WasPressedThisFrame())
            {
                CurrentTarget.Interact(this);
            }
        }

        private IInteractable FindTarget()
        {
            Ray ray = new Ray(rayOrigin.position, rayOrigin.forward);
            int hitCount = Physics.RaycastNonAlloc(
                ray,
                _raycastHits,
                range,
                interactMask,
                QueryTriggerInteraction.Ignore);

            float closestDistance = float.MaxValue;
            Collider closestCollider = null;

            for (int i = 0; i < hitCount; i++)
            {
                Collider hitCollider = _raycastHits[i].collider;
                if (hitCollider == null || hitCollider.transform.IsChildOf(transform))
                {
                    continue;
                }

                if (_raycastHits[i].distance < closestDistance)
                {
                    closestDistance = _raycastHits[i].distance;
                    closestCollider = hitCollider;
                }
            }

            return closestCollider != null
                ? closestCollider.GetComponentInParent<IInteractable>()
                : null;
        }

        private void OnGUI()
        {
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                return;
            }

            EnsureStyles();
            EnsureCrosshairTexture();

            float centerX = Screen.width * 0.5f;
            float centerY = Screen.height * 0.5f;
            float dotSize = Mathf.Max(minCrosshairSize, Screen.height * crosshairHeightFraction);

            Rect dotRect = new Rect(
                centerX - (dotSize * 0.5f),
                centerY - (dotSize * 0.5f),
                dotSize,
                dotSize);

            Color previousColor = GUI.color;
            GUI.color = new Color(1.0f, 1.0f, 1.0f, crosshairAlpha);
            GUI.DrawTexture(dotRect, _crosshairTexture, ScaleMode.ScaleToFit, true);
            GUI.color = previousColor;

            if (CurrentTarget == null || !CurrentTarget.CanInteract)
            {
                return;
            }

            string promptText = "[E] " + CurrentTarget.GetPrompt();
            float labelWidth = 400.0f;
            float labelHeight = 32.0f;
            Rect labelRect = new Rect(
                centerX - (labelWidth * 0.5f),
                centerY + promptOffsetY,
                labelWidth,
                labelHeight);
            Rect shadowRect = new Rect(
                labelRect.x + 1.0f,
                labelRect.y + 1.0f,
                labelRect.width,
                labelRect.height);

            GUI.Label(shadowRect, promptText, _promptShadowStyle);
            GUI.Label(labelRect, promptText, _promptStyle);
        }

        private void EnsureCrosshairTexture()
        {
            if (_crosshairTexture != null)
            {
                return;
            }

            _crosshairTexture = new Texture2D(CrosshairTextureSize, CrosshairTextureSize, TextureFormat.RGBA32, false)
            {
                name = "CrosshairDot_Generated",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            float center = (CrosshairTextureSize - 1) * 0.5f;
            float innerRadius = CrosshairTextureSize * 0.34f;
            float outerRadius = CrosshairTextureSize * 0.46f;
            Color32[] pixels = new Color32[CrosshairTextureSize * CrosshairTextureSize];

            for (int y = 0; y < CrosshairTextureSize; y++)
            {
                for (int x = 0; x < CrosshairTextureSize; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt((dx * dx) + (dy * dy));
                    float t = Mathf.Clamp01(Mathf.InverseLerp(outerRadius, innerRadius, dist));
                    float alpha = t * t * (3.0f - (2.0f * t));
                    pixels[(y * CrosshairTextureSize) + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255.0f));
                }
            }

            _crosshairTexture.SetPixels32(pixels);
            _crosshairTexture.Apply(false, true);
        }

        private void EnsureStyles()
        {
            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.UpperCenter,
                    fontSize = promptFontSize
                };
                _promptStyle.normal.textColor = Color.white;
            }

            if (_promptShadowStyle == null)
            {
                _promptShadowStyle = new GUIStyle(_promptStyle);
                _promptShadowStyle.normal.textColor = new Color(0.0f, 0.0f, 0.0f, 0.85f);
            }
        }
    }
}
