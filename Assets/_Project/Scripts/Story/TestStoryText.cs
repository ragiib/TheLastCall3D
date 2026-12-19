// TEST DRAFT, to be replaced by the story writer's final text.
namespace TheLastCall.Story
{
    public static class TestStoryText
    {
        // Flag constants used by the test game slice
        public const string FlagNoteRead2 = "NoteRead_2";
        public const string FlagHallPhotoSeen = "HallPhotoSeen";
        public const string FlagPhotosChanged = "PhotosChanged";
        public const string FlagPhoneRinging = "PhoneRinging";
        public const string FlagPhoneAnswered = "PhoneAnswered";
        public const string FlagEndingA = "EndingA";
        public const string FlagEndingB = "EndingB";
        public const string FlagChapterEnd = "ChapterEnd";

        // Approved / required exact lines
        public const string SpeakerAdrian = "Adrian";
        public const string SpeakerUnknown = "???";
        public const string LineMia = "Mia?";
        public const string LineShouldntHaveComeBack = "You shouldn't have come back.";
        public const string LinePhoneCall = "Adrian... please come home. He's still here.";

        // Objectives (UI hints)
        public const string ObjGoInside = "Go inside.";
        public const string ObjFindWayUp = "Find a way upstairs.";
        public const string ObjFindKey = "Find the key.";
        public const string ObjOpenLandingDoor = "Open the door at the top of the stairs.";
        public const string ObjFindFootsteps = "Find where the footsteps came from.";
        public const string ObjAnswerPhone = "Answer the phone.";

        // Adrian's three thought subtitles (objectives)
        public const string ThoughtLockedDoor = "The stairs are blocked. That door needs a key.";
        public const string ThoughtFindKey = "Maybe the key is still downstairs. Check the kitchen.";
        public const string ThoughtGoUp = "I have the key. Now to get upstairs.";

        // Living room note (42 words)
        public const string LivingNoteTitle = "Folded Note";
        public const string LivingNoteBody =
            "Stop calling the house after midnight. There is no one upstairs. " +
            "The clock in the hall stopped at 3:17 again. If you hear her voice, do not answer. " +
            "I locked the landing door. The spare key is in the kitchen drawer.";

        // Frozen clock inspect text
        public const string ClockInspectText = "Three seventeen. Every hand is stuck. The glass feels cold.";

        // Hall photo inspect text (before and after swap)
        public const string HallPhotoBeforeText = "Four shapes in the frame. Me, Mom, Dad, and Mia.";
        public const string HallPhotoAfterText = "Wait. There are only three of us now.";

        // Bedroom_B note (39 words)
        public const string BedroomNoteTitle = "Torn Page";
        public const string BedroomNoteBody =
            "I went through the albums again. Every picture has only three chairs at the table. " +
            "Three coats by the door. No height marks on the frame. Either I am losing my mind, " +
            "or someone wanted her gone from them.";

        // Final choice
        public const string FinalChoiceQuestion = "What do you do?";
        public const string FinalChoiceA = "Stay and look for her.";
        public const string FinalChoiceB = "Leave the house.";

        // Endings (each <= 40 words)
        public const string EndingATitle = "Still Ringing";
        public const string EndingABody =
            "You climb into the dark and call her name. Footsteps answer from the room behind you. " +
            "Downstairs, the porch door clicks shut. On the landing, the phone stops ringing, " +
            "and a line goes quiet at 3:17.";

        public const string EndingBTitle = "The Cold Road";
        public const string EndingBBody =
            "You break the lock on the front door and run into the rain. The house shrinks behind the fog. " +
            "Three miles out, your phone lights up. One missed call. No caller ID. 3:17 AM.";
    }
}
