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
        [SerializeField] private float crosshairSize = 6.0f;
        [SerializeField] private float promptOffsetY = 24.0f;
        [SerializeField] private int promptFontSize = 18;

        public IInteractable CurrentTarget { get; private set; }

        private readonly RaycastHit[] _raycastHits = new RaycastHit[16];

        private InputActionMap _inputActions;
        private InputAction _interactAction;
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

            float centerX = Screen.width * 0.5f;
            float centerY = Screen.height * 0.5f;

            Rect dotRect = new Rect(
                centerX - (crosshairSize * 0.5f),
                centerY - (crosshairSize * 0.5f),
                crosshairSize,
                crosshairSize);
            GUI.DrawTexture(dotRect, Texture2D.whiteTexture);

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
