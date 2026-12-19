using TheLastCall.Story;
using UnityEngine;

namespace TheLastCall.UI
{
    public class ObjectiveHints : MonoBehaviour
    {
        private string _currentObjective = TestStoryText.ObjGoInside;
        private bool _shownThoughtLocked;
        private bool _shownThoughtKey;
        private bool _shownThoughtUp;
        private bool _subscribed;

        private GUIStyle _textStyle;
        private GUIStyle _shadowStyle;

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            TrySubscribe();
            UpdateObjective();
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

        private void HandleFlagChanged(string flag)
        {
            UpdateObjective();
        }

        private void UpdateObjective()
        {
            if (StoryState.Instance == null)
            {
                _currentObjective = TestStoryText.ObjGoInside;
                return;
            }

            bool entered = StoryState.Instance.HasFlag(StoryFlags.EnteredHouse);
            bool heardVoice = StoryState.Instance.HasFlag(StoryFlags.HeardVoice);
            bool noteRead = StoryState.Instance.HasFlag(StoryFlags.NoteRead_1);
            bool keyFound = StoryState.Instance.HasFlag(StoryFlags.KeyFound);
            bool landingUnlocked = StoryState.Instance.HasFlag(StoryFlags.LandingUnlocked);
            bool phoneRinging = StoryState.Instance.HasFlag(TestStoryText.FlagPhoneRinging);
            bool phoneAnswered = StoryState.Instance.HasFlag(TestStoryText.FlagPhoneAnswered);

            if (phoneAnswered)
            {
                _currentObjective = string.Empty;
            }
            else if (phoneRinging)
            {
                _currentObjective = TestStoryText.ObjAnswerPhone;
            }
            else if (landingUnlocked)
            {
                _currentObjective = TestStoryText.ObjFindFootsteps;
            }
            else if (keyFound)
            {
                _currentObjective = TestStoryText.ObjOpenLandingDoor;
                if (!_shownThoughtUp)
                {
                    _shownThoughtUp = true;
                    SubtitleSystem.Instance?.Show(TestStoryText.SpeakerAdrian, TestStoryText.ThoughtGoUp, 3.0f);
                }
            }
            else if (noteRead)
            {
                _currentObjective = TestStoryText.ObjFindKey;
                if (!_shownThoughtKey)
                {
                    _shownThoughtKey = true;
                    SubtitleSystem.Instance?.Show(TestStoryText.SpeakerAdrian, TestStoryText.ThoughtFindKey, 3.2f);
                }
            }
            else if (heardVoice)
            {
                _currentObjective = TestStoryText.ObjFindWayUp;
                if (!_shownThoughtLocked)
                {
                    _shownThoughtLocked = true;
                    SubtitleSystem.Instance?.Show(TestStoryText.SpeakerAdrian, TestStoryText.ThoughtLockedDoor, 3.2f);
                }
            }
            else if (!entered)
            {
                _currentObjective = TestStoryText.ObjGoInside;
            }
        }

        private void OnGUI()
        {
            if (string.IsNullOrEmpty(_currentObjective))
            {
                return;
            }

            if (TitleScreen.Active != null && TitleScreen.Active.IsShowing)
            {
                return;
            }

            if (_textStyle == null)
            {
                _textStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    alignment = TextAnchor.UpperLeft
                };
                _textStyle.normal.textColor = new Color(0.92f, 0.91f, 0.86f, 0.88f);
            }

            if (_shadowStyle == null)
            {
                _shadowStyle = new GUIStyle(_textStyle);
                _shadowStyle.normal.textColor = new Color(0.0f, 0.0f, 0.0f, 0.85f);
            }

            Rect rect = new Rect(18.0f, 14.0f, 460.0f, 28.0f);
            Rect shadow = new Rect(rect.x + 1.0f, rect.y + 1.0f, rect.width, rect.height);
            GUI.Label(shadow, _currentObjective, _shadowStyle);
            GUI.Label(rect, _currentObjective, _textStyle);
        }
    }
}
