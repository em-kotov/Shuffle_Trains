using System.Collections.Generic;

namespace ShuffleCats.LevelManagers.Hint
{
    internal sealed class HintRider
    {
        public int Index { get; set; }

        public int Right { get; set; }

        public List<int> Wrong { get; set; }

        public HintRider Copy() => new HintRider { Index = Index, Right = Right, Wrong = new List<int>(Wrong) };
    }
}
