using TheLastCall.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLastCall.Player
{
    public class Flashlight : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform lightParent;

        [Header("Light Settings")]
        [SerializeField] private float range = 18.0f;
        [SerializeField] private float spotAngle = 50.0f;
        [SerializeField] private float intensity = 8.0f;
        [SerializeField] private Color color = new Color(1.0f, 0.94f, 0.82f, 1.0f);
        [SerializeField] private LightShadows shadows = LightShadows.Soft;

        public bool IsOn { get; private set; }

        private Light _spotLight;
        private NoteReaderUI _noteReaderUI;
        private InputActionMap _inputActions;
        private InputAction _toggleAction;

        private void Awake()
        {
            if (lightParent == null)
            {
                Debug.LogError(
                    $"{nameof(Flashlight)} on '{name}' requires lightParent to be assigned. Disabling component.",
                    this);
                enabled = false;
                return;
            }

            _noteReaderUI = GetComponent<NoteReaderUI>();

            GameObject lightObject = new GameObject("Flashlight_SpotLight");
            lightObject.transform.SetParent(lightParent, false);
            lightObject.transform.localPosition = Vector3.zero;
            lightObject.transform.localRotation = Quaternion.identity;

            _spotLight = lightObject.AddComponent<Light>();
            _spotLight.type = LightType.Spot;
            _spotLight.range = range;
            _spotLight.spotAngle = spotAngle;
            _spotLight.intensity = intensity;
            _spotLight.color = color;
            _spotLight.shadows = shadows;
            _spotLight.enabled = false;

            _inputActions = new InputActionMap("Flashlight");
            _toggleAction = _inputActions.AddAction("Toggle", InputActionType.Button);
            _toggleAction.AddBinding("<Keyboard>/f");
        }

        private void OnEnable()
        {
            _inputActions?.Enable();
        }

        private void OnDisable()
        {
            _inputActions?.Disable();
        }

        private void OnDestroy()
        {
            _inputActions?.Dispose();

            if (_spotLight != null)
            {
                Destroy(_spotLight.gameObject);
            }
        }

        private void Update()
        {
            if (_noteReaderUI != null && _noteReaderUI.IsOpen)
            {
                return;
            }

            if (_toggleAction.WasPressedThisFrame())
            {
                IsOn = !IsOn;
                _spotLight.enabled = IsOn;
            }
        }
    }
}
