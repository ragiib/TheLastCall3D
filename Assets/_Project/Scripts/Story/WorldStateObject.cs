using UnityEngine;

namespace TheLastCall.Story
{
    public class WorldStateObject : MonoBehaviour
    {
        [Header("Story Flag")]
        [SerializeField] private string flag;

        [Header("Objects")]
        [SerializeField] private GameObject[] showWhenSet;
        [SerializeField] private GameObject[] showWhenNotSet;

        private bool _subscribed;

        private void OnEnable()
        {
            TrySubscribe();
            ApplyState();
        }

        private void Start()
        {
            TrySubscribe();
            ApplyState();
        }

        private void OnDisable()
        {
            if (_subscribed && StoryState.Instance != null)
            {
                StoryState.Instance.OnChanged -= HandleFlagChanged;
                _subscribed = false;
            }
        }

        private void TrySubscribe()
        {
            if (!_subscribed && StoryState.Instance != null)
            {
                StoryState.Instance.OnChanged += HandleFlagChanged;
                _subscribed = true;
            }
        }

        private void HandleFlagChanged(string changedFlag)
        {
            if (changedFlag == null || changedFlag == flag)
            {
                ApplyState();
            }
        }

        public void ApplyState()
        {
            bool isSet = !string.IsNullOrEmpty(flag) && StoryState.Instance != null && StoryState.Instance.HasFlag(flag);

            if (showWhenSet != null)
            {
                for (int i = 0; i < showWhenSet.Length; i++)
                {
                    if (showWhenSet[i] != null)
                    {
                        showWhenSet[i].SetActive(isSet);
                    }
                }
            }

            if (showWhenNotSet != null)
            {
                for (int i = 0; i < showWhenNotSet.Length; i++)
                {
                    if (showWhenNotSet[i] != null)
                    {
                        showWhenNotSet[i].SetActive(!isSet);
                    }
                }
            }
        }
    }
}
