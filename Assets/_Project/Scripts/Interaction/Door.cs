using TheLastCall.Audio;
using TheLastCall.Story;
using UnityEngine;

namespace TheLastCall.Interaction
{
    public class Door : MonoBehaviour, IInteractable
    {
        [Header("Door Settings")]
        [SerializeField] private float openAngle = 100.0f;
        [SerializeField] private float speed = 3.0f;
        [SerializeField] private bool startOpen;
        [SerializeField] private bool isLocked;
        [SerializeField] private string lockedMessage = "It's locked.";
        [SerializeField] private float slamDuration = 0.15f;

        [Header("Key Settings")]
        [SerializeField] private ItemData requiredItem;
        [SerializeField] private string unlockFlag;

        public bool IsOpen { get; private set; }
        public bool IsLocked => isLocked;

        // Keep CanInteract true while locked so InteractionController still displays lockedMessage.
        public bool CanInteract => true;

        private Quaternion _closedRotation;
        private bool _hasClosedRotation;
        private bool _isSlamming;
        private float _slamElapsed;
        private Quaternion _slamStartRotation;

        private void Awake()
        {
            EnsureClosedRotation();
        }

        private void Start()
        {
            if (startOpen)
            {
                SetOpenInstant(true);
            }
        }

        private void Update()
        {
            if (_isSlamming)
            {
                _slamElapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(_slamElapsed / Mathf.Max(0.01f, slamDuration));
                float eased = progress * progress;
                transform.localRotation = Quaternion.Slerp(_slamStartRotation, _closedRotation, eased);

                if (progress >= 1.0f)
                {
                    _isSlamming = false;
                    transform.localRotation = _closedRotation;
                }
                return;
            }

            Quaternion targetRotation = IsOpen
                ? _closedRotation * Quaternion.Euler(0.0f, openAngle, 0.0f)
                : _closedRotation;

            if (Quaternion.Angle(transform.localRotation, targetRotation) <= 0.05f)
            {
                transform.localRotation = targetRotation;
                return;
            }

            float t = 1.0f - Mathf.Exp(-speed * Time.deltaTime);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRotation, t);
        }

        public string GetPrompt()
        {
            if (isLocked)
            {
                return CanUnlockWith(Inventory.Active) ? "Unlock door" : lockedMessage;
            }

            return IsOpen ? "Close door" : "Open door";
        }

        public void Interact(InteractionController interactor)
        {
            if (isLocked)
            {
                Inventory inventory = interactor != null ? interactor.GetComponentInParent<Inventory>() : null;
                if (CanUnlockWith(inventory))
                {
                    Unlock();
                    if (!string.IsNullOrEmpty(unlockFlag) && StoryState.Instance != null)
                    {
                        StoryState.Instance.SetFlag(unlockFlag);
                    }
                }
                return;
            }

            IsOpen = !IsOpen;
        }

        public void Unlock()
        {
            isLocked = false;
        }

        public void Lock()
        {
            isLocked = true;
        }

        public bool OpenForAI()
        {
            if (isLocked || IsOpen)
            {
                return false;
            }

            IsOpen = true;
            if (GameAudio.Instance != null)
            {
                GameAudio.Instance.Play3D(GameAudio.Instance.DoorCreakClip, transform.position, 0.65f, 0.95f);
            }
            return true;
        }

        public void SetOpenInstant(bool open)
        {
            EnsureClosedRotation();
            _isSlamming = false;
            IsOpen = open;
            transform.localRotation = open
                ? _closedRotation * Quaternion.Euler(0.0f, openAngle, 0.0f)
                : _closedRotation;
        }

        public void SlamShut()
        {
            EnsureClosedRotation();
            isLocked = true;
            requiredItem = null;
            lockedMessage = "It won't open.";
            IsOpen = false;

            if (Quaternion.Angle(transform.localRotation, _closedRotation) <= 0.5f)
            {
                _isSlamming = false;
                transform.localRotation = _closedRotation;
                return;
            }

            _slamStartRotation = transform.localRotation;
            _slamElapsed = 0.0f;
            _isSlamming = true;
        }

        private void EnsureClosedRotation()
        {
            if (!_hasClosedRotation)
            {
                _closedRotation = transform.localRotation;
                _hasClosedRotation = true;
            }
        }

        private bool CanUnlockWith(Inventory inventory)
        {
            return isLocked && requiredItem != null && inventory != null && inventory.Has(requiredItem);
        }
    }
}
