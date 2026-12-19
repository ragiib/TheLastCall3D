using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCall.Story
{
    public class StoryState : MonoBehaviour
    {
        public static StoryState Instance { get; private set; }

        public event Action<string> OnChanged;

        private readonly HashSet<string> _flags = new HashSet<string>();
        private readonly Dictionary<string, int> _ints = new Dictionary<string, int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeBeforeSceneLoad()
        {
            if (Instance != null)
            {
                return;
            }

            GameObject storyStateObject = new GameObject(nameof(StoryState));
            storyStateObject.AddComponent<StoryState>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void SetFlag(string flag)
        {
            if (string.IsNullOrEmpty(flag))
            {
                return;
            }

            if (_flags.Add(flag))
            {
                OnChanged?.Invoke(flag);
            }
        }

        public void ClearFlag(string flag)
        {
            if (string.IsNullOrEmpty(flag))
            {
                return;
            }

            if (_flags.Remove(flag))
            {
                OnChanged?.Invoke(flag);
            }
        }

        public bool HasFlag(string flag)
        {
            return !string.IsNullOrEmpty(flag) && _flags.Contains(flag);
        }

        public IReadOnlyCollection<string> GetAllFlags()
        {
            return _flags;
        }

        public void SetInt(string key, int value)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            if (!_ints.TryGetValue(key, out int existing) || existing != value)
            {
                _ints[key] = value;
                OnChanged?.Invoke(key);
            }
        }

        public int GetInt(string key, int defaultValue = 0)
        {
            if (string.IsNullOrEmpty(key))
            {
                return defaultValue;
            }

            return _ints.TryGetValue(key, out int value) ? value : defaultValue;
        }

        public void ResetAll()
        {
            _flags.Clear();
            _ints.Clear();
            OnChanged?.Invoke(null);
        }

        public StoryStateData GetSaveData()
        {
            StoryStateData data = new StoryStateData();

            foreach (string flag in _flags)
            {
                data.flags.Add(flag);
            }

            foreach (KeyValuePair<string, int> pair in _ints)
            {
                data.ints.Add(new StoryIntEntry(pair.Key, pair.Value));
            }

            return data;
        }

        public void LoadSaveData(StoryStateData data)
        {
            _flags.Clear();
            _ints.Clear();

            if (data != null)
            {
                if (data.flags != null)
                {
                    for (int i = 0; i < data.flags.Count; i++)
                    {
                        if (!string.IsNullOrEmpty(data.flags[i]))
                        {
                            _flags.Add(data.flags[i]);
                        }
                    }
                }

                if (data.ints != null)
                {
                    for (int i = 0; i < data.ints.Count; i++)
                    {
                        StoryIntEntry entry = data.ints[i];
                        if (entry != null && !string.IsNullOrEmpty(entry.key))
                        {
                            _ints[entry.key] = entry.value;
                        }
                    }
                }
            }

            OnChanged?.Invoke(null);
        }
    }
}
