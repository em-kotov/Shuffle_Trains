using System.Collections.Generic;
using ShuffleCats.Car.Subscribers;
using ShuffleCats.Parking;
using ShuffleCats.Sorting;
using ShuffleCats.Tracks;

namespace ShuffleCats.LevelManagers.Tutorial
{
    internal static class TutorialCatSelector
    {
        public static Subscriber FindParked(IReadOnlyList<Subscriber> cats, CatColor color)
        {
            foreach (Subscriber cat in cats)
            {
                if (cat != null && cat.gameObject.activeInHierarchy && cat.Color == color
                    && cat.Parking.isActiveAndEnabled && cat.Parking.IsAtBorderCell == false)
                    return cat;
            }

            return null;
        }

        public static Subscriber FindDemoCat(
            IReadOnlyList<Subscriber> cats,
            TrackRegistrator track,
            ParkingRegistrator parking)
        {
            if (track.HasAvailableSlot() == false || parking.HasMovingCars())
                return null;

            foreach (Subscriber cat in cats)
            {
                if (cat != null && (cat.Sorter.IsSorting || (cat.Parking.enabled && cat.Parking.IsAtBorderCell)))
                    return null;
            }

            foreach (Subscriber cat in cats)
            {
                if (cat != null && cat.Color == CatColor.Green && cat.Parking.isActiveAndEnabled
                    && cat.Parking.IsAtBorderCell == false && cat.Parking.GetBlockingCars().Count == 0)
                    return cat;
            }

            return null;
        }
    }
}
