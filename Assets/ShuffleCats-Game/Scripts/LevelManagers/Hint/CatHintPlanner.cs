using System.Collections.Generic;
using System.Text;

namespace ShuffleCats.LevelManagers.Hint
{
    public sealed class CatHintPlanner
    {
        private readonly HintCat[] Cats;
        private readonly int TrackCapacity;
        private readonly HashSet<string> Failed = new HashSet<string>();
        private int _budget;

        public CatHintPlanner(HintCat[] cats, int capacity)
        {
            Cats = cats;
            TrackCapacity = capacity;
        }

        public int FindNext(ulong parked, int[] activeOrder, StationState[] stations, int nodeBudget = 6000)
        {
            const int maximumSupportedCats = 63;

            if (Cats.Length > maximumSupportedCats || TrackCapacity <= 0 || parked == 0)
                return -1;

            Failed.Clear();
            _budget = nodeBudget;
            var state = new HintState { Parked = parked, Stations = (StationState[])stations.Clone() };

            foreach (int index in activeOrder)
                state.Active.Add(CreateRider(index));

            Settle(state);

            if (state.Active.Count >= TrackCapacity)
                return -1;

            foreach (int index in GetLaunchChoices(state))
            {
                HintState next = Launch(state, index);

                if (CanFinish(next))
                    return index;
            }

            return -1;
        }

        private static string BuildStateKey(HintState state)
        {
            var key = new StringBuilder().Append(state.Parked).Append('|');

            foreach (HintRider rider in state.Active)
            {
                key.Append(rider.Index).Append(':').Append(rider.Right).Append(':');

                foreach (int color in rider.Wrong)
                    key.Append(color).Append(',');

                key.Append(';');
            }

            key.Append('|');

            foreach (StationState station in state.Stations)
            {
                int stationColor;

                if (station.Count == 0)
                {
                    stationColor = -1;
                }
                else
                {
                    stationColor = station.Color;
                }

                key.Append(stationColor).Append(':').Append(station.Count).Append(';');
            }

            return key.ToString();
        }

        private HintRider CreateRider(int index) => new HintRider
        {
            Index = index, Right = Cats[index].Right, Wrong = new List<int>(Cats[index].Wrong),
        };

        private HintState Launch(HintState state, int index)
        {
            HintState next = state.Copy();
            next.Parked &= ~(1UL << index);
            next.Active.Add(CreateRider(index));
            Settle(next);
            return next;
        }

        private bool CanFinish(HintState state)
        {
            if (state.Parked == 0 && state.Active.Count == 0)
                return true;

            if (--_budget <= 0 || state.Active.Count >= TrackCapacity)
                return false;

            string key = BuildStateKey(state);

            if (Failed.Add(key) == false)
                return false;

            foreach (int index in GetLaunchChoices(state))
            {
                if (CanFinish(Launch(state, index)))
                    return true;
            }

            return false;
        }

        private List<int> GetLaunchChoices(HintState state)
        {
            var choices = new List<int>();

            for (int i = 0; i < Cats.Length; i++)
            {
                if ((state.Parked & (1UL << i)) != 0 && (Cats[i].Blockers & state.Parked) == 0)
                    choices.Add(i);
            }

            choices.Sort((a, b) =>
            {
                int difference = CalculatePickupScore(b, state) - CalculatePickupScore(a, state);

                if (difference != 0)
                {
                    return difference;
                }
                else
                {
                    return a.CompareTo(b);
                }
            });
            return choices;
        }

        private int CalculatePickupScore(int index, HintState state)
        {
            int score = 0;

            foreach (StationState station in state.Stations)
            {
                if (station.Count > 0 && station.Color == Cats[index].Color)
                    score += station.Count;
            }

            return score;
        }

        private void Settle(HintState state)
        {
            bool changed;

            do
            {
                changed = false;

                foreach (HintRider rider in state.Active)
                {
                    HintCat cat = Cats[rider.Index];

                    for (int s = 0; s < state.Stations.Length; s++)
                    {
                        StationState station = state.Stations[s];
                        changed |= DropPassengers(rider, state.Stations, ref station);

                        while (station.Count > 0 && station.Color == cat.Color &&
                            rider.Right + rider.Wrong.Count < cat.Capacity)
                        {
                            station.Count--;
                            rider.Right++;
                            changed = true;
                        }

                        state.Stations[s] = station;
                    }
                }

                state.Active.RemoveAll(rider => rider.Wrong.Count == 0 && rider.Right == Cats[rider.Index].Capacity);
            }
            while (changed);
        }

        private static bool DropPassengers(HintRider rider, StationState[] stations, ref StationState station)
        {
            if (rider.Wrong.Count == 0 || station.Count == 0 && !HasColorWithoutStation(rider.Wrong, stations))
                return false;

            int color = station.Count > 0 ? station.Color : rider.Wrong[0];
            int initialCount = station.Count;
            for (int i = 0; i < rider.Wrong.Count && station.Count < station.Capacity;)
            {
                if (rider.Wrong[i] != color)
                {
                    i++;
                    continue;
                }

                rider.Wrong.RemoveAt(i);
                station.Color = color;
                station.Count++;
            }

            return station.Count != initialCount;
        }

        private static bool HasColorWithoutStation(List<int> colors, StationState[] stations)
        {
            foreach (int color in colors)
            {
                bool hasStation = false;
                for (int i = 0; i < stations.Length && !hasStation; i++)
                    hasStation = stations[i].Count > 0 && stations[i].Color == color;

                if (!hasStation)
                    return true;
            }

            return false;
        }

        public struct StationState
        {
            public int Color;
            public int Count;
            public int Capacity;
        }
    }

    public sealed class HintCat
    {
        public int Color { get; set; }

        public int Capacity { get; set; }

        public int Right { get; set; }

        public int[] Wrong { get; set; }

        public ulong Blockers { get; set; }
    }

    internal sealed class HintRider
    {
        public int Index { get; set; }

        public int Right { get; set; }

        public List<int> Wrong { get; set; }

        public HintRider Copy() => new HintRider { Index = Index, Right = Right, Wrong = new List<int>(Wrong) };
    }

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
