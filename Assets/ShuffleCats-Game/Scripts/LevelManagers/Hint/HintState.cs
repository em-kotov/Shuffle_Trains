using System.Collections.Generic;

namespace ShuffleCats.LevelManagers.Hint
{
    internal sealed class HintState
    {
        public ulong Parked { get; set; }

        public List<HintRider> Active { get; } = new List<HintRider>();

        public CatHintPlanner.StationState[] Stations { get; set; }

        public HintState Copy()
        {
            var copy = new HintState { Parked = Parked, Stations = (CatHintPlanner.StationState[])Stations.Clone() };

            foreach (HintRider rider in Active)
                copy.Active.Add(rider.Copy());

            return copy;
        }
    }
}
