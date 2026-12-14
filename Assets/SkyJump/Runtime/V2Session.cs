namespace SkyJump
{
    // 外壳与各场景之间只传这一次性选择，避免场景互相持有引用。
    public static class V2Session
    {
        public static bool AutoStart;
        public static bool StoryMode;
        public static bool IsGirl;
        public static int StartStage;

        public static Traveler Character => IsGirl ? Traveler.Girl : Traveler.Fox;
    }
}
