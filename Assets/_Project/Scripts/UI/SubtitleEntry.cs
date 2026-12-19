namespace TheLastCall.UI
{
    public class SubtitleEntry
    {
        public readonly string Speaker;
        public readonly string Text;
        public readonly float Duration;

        public SubtitleEntry(string speaker, string text, float duration)
        {
            Speaker = speaker;
            Text = text;
            Duration = duration;
        }
    }
}
