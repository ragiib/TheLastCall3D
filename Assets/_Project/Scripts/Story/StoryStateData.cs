using System;
using System.Collections.Generic;

namespace TheLastCall.Story
{
    [Serializable]
    public class StoryStateData
    {
        public List<string> flags = new List<string>();
        public List<StoryIntEntry> ints = new List<StoryIntEntry>();
    }
}
