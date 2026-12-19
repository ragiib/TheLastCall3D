using System;

namespace TheLastCall.Story
{
    [Serializable]
    public class StoryIntEntry
    {
        public string key;
        public int value;

        public StoryIntEntry()
        {
        }

        public StoryIntEntry(string key, int value)
        {
            this.key = key;
            this.value = value;
        }
    }
}
