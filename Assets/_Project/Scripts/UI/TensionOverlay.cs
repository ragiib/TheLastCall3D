using TheLastCall.Core;
using TheLastCall.Player;
using UnityEngine;

namespace TheLastCall.UI
{
    public class TensionOverlay : MonoBehaviour
    {
        private const int VignetteSize = 128;

        [Header("Vignette")]
        [SerializeField] private float maxAlpha = 0.78f;
        [SerializeField] private float redTintThreshold = 0.7f;

        [Header("Flashlight Flicker")]
        [SerializeField] private float flickerThreshold = 0.55f;
        [SerializeField] private float maxIntensityDrop = 0.35f;

        private Texture2D _vignetteTexture;
        private Light _flashlightLight;
        private float _baseFlashlightIntensity;
        private bool _hasBaseIntensity;

        private void OnDestroy()
        {
            if (_vignetteTexture != null)
            {
                Destroy(_vignetteTexture);
                _vignetteTexture = null;
            }

            if (_flashlightLight != null && _hasBaseIntensity)
            {
                _flashlightLight.intensity = _baseFlashlightIntensity;
            }
        }

        private void Update()
        {
            UpdateFlashlightFlicker(TensionSystem.Tension);
        }

        private void UpdateFlashlightFlicker(float tension)
        {
            if (_flashlightLight == null)
            {
                FirstPersonController player = FindAnyObjectByType<FirstPersonController>();
                if (player != null)
                {
                    Light[] lights = player.GetComponentsInChildren<Light>(true);
                    for (int i = 0; i < lights.Length; i++)
                    {
                        if (lights[i].type == LightType.Spot)
                        {
                            _flashlightLight = lights[i];
                            _baseFlashlightIntensity = lights[i].intensity;
                            _hasBaseIntensity = true;
                            break;
                        }
                    }
                }
            }

            if (_flashlightLight == null || !_hasBaseIntensity)
            {
                return;
            }

            if (tension <= flickerThreshold)
            {
                _flashlightLight.intensity = _baseFlashlightIntensity;
                return;
            }

            float factor = Mathf.InverseLerp(flickerThreshold, 1.0f, tension);
            float noise = Mathf.PerlinNoise(Time.time * 14.0f, 0.37f);
            float dip = noise < 0.25f ? maxIntensityDrop * factor : (noise - 0.5f) * 0.12f * factor;
            _flashlightLight.intensity = _baseFlashlightIntensity * Mathf.Clamp(1.0f - dip, 0.45f, 1.05f);
        }

        private void OnGUI()
        {
            float tension = TensionSystem.Tension;
            if (tension <= 0.02f)
            {
                return;
            }

            EnsureVignetteTexture();

            float alpha = Mathf.Clamp01(tension * maxAlpha);
            float redAmount = tension > redTintThreshold
                ? Mathf.InverseLerp(redTintThreshold, 1.0f, tension)
                : 0.0f;

            Color tint = Color.Lerp(Color.black, new Color(0.45f, 0.02f, 0.02f, 1.0f), redAmount * 0.75f);
            tint.a = alpha;

            Color prev = GUI.color;
            int prevDepth = GUI.depth;
            GUI.depth = 100;
            GUI.color = tint;
            GUI.DrawTexture(new Rect(0.0f, 0.0f, Screen.width, Screen.height), _vignetteTexture, ScaleMode.StretchToFill, true);
            GUI.color = prev;
            GUI.depth = prevDepth;
        }

        private void EnsureVignetteTexture()
        {
            if (_vignetteTexture != null)
            {
                return;
            }

            _vignetteTexture = new Texture2D(VignetteSize, VignetteSize, TextureFormat.RGBA32, false)
            {
                name = "TensionVignette_Generated",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color32[] pixels = new Color32[VignetteSize * VignetteSize];
            float half = (VignetteSize - 1) * 0.5f;

            for (int y = 0; y < VignetteSize; y++)
            {
                for (int x = 0; x < VignetteSize; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float dist = Mathf.Sqrt((nx * nx) + (ny * ny));
                    float alpha = Mathf.Clamp01(Mathf.InverseLerp(0.32f, 1.18f, dist));
                    alpha = alpha * alpha;
                    pixels[(y * VignetteSize) + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255.0f));
                }
            }

            _vignetteTexture.SetPixels32(pixels);
            _vignetteTexture.Apply(false, true);
        }
    }
}
