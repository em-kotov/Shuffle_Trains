namespace ShuffleCats.LevelManagers.Hint
{
    public sealed class HintCat
    {
        public int Color { get; set; }

        public int Capacity { get; set; }

        public int Right { get; set; }

        public int[] Wrong { get; set; }

        public ulong Blockers { get; set; }
    }
}
