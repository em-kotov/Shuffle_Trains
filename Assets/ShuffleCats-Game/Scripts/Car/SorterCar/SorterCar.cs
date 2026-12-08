using System.Collections;
using System.Collections.Generic;
using ShuffleCats.Passengers;
using ShuffleCats.Sorting;
using ShuffleCats.Stations;
using UnityEngine;

namespace ShuffleCats.Car.Sorting
{
    public class SorterCar : MonoBehaviour
    {
        private readonly HashSet<Station> VisitedStations = new();
        private CatColor _catColor;
        private SorterRegistrator _sorterRegistrator;

        public PassengerTracker Passengers { get; } = new();

        public bool IsFinished { get; private set; }

        public bool IsSorting { get; private set; }

        public void Initialize(
            List<Passenger> passengers,
            List<Transform> holdPoints,
            CatColor catColor,
            SorterRegistrator sorterRegistrator)
        {
            VisitedStations.Clear();
            _catColor = catColor;
            _sorterRegistrator = sorterRegistrator;

            _sorterRegistrator.Register(this);
            Passengers.Initialize(passengers, holdPoints);

            for (int i = 0; i < holdPoints.Count; i++)
            {
                AssignPassenger(passengers[i], holdPoints[i]);
            }

            IsFinished = false;
        }

        public bool HasVisitedStation(Station station)
        {
            return VisitedStations.Contains(station);
        }

        public void Sort(Station station)
        {
            if (station.TrySetCurrentCar(this))
            {
                VisitedStations.Add(station);
                IsSorting = true;
                StartCoroutine(ImitateSorting(station));
            }
        }

        public void ResetStationProgress()
        {
            VisitedStations.Clear();
        }

        public bool CanExchangeWith(Station station)
        {
            if (IsFinished)
                return false;

            if (CanDropPassengers(station) && Passengers.GetDropOffPassengers(
                station.CatColor,
                station.GetFreeSeats().Count).Count > 0)
                return true;

            return Passengers.HasFreeSeats() &&
                   station.PassengerCount > 0 && station.CatColor == _catColor;
        }

        private void FinishSortingIfComplete()
        {
            if (!Passengers.HasPassengersToSort())
            {
                IsFinished = true;
                _sorterRegistrator.Unregister(this);
            }
        }

        private bool CanDropPassengers(Station station)
        {
            if (station.CatColor != CatColor.Uncolored)
                return true;

            foreach (CatColor color in Passengers.WrongPassengerColors)
            {
                if (_sorterRegistrator.HaveStationInColor(color) == false)
                    return true;
            }

            return false;
        }

        private IEnumerator ImitateSorting(Station station)
        {
            const float timeForPassenger = 0.25f;
            WaitForSeconds wait = new WaitForSeconds(timeForPassenger);

            if (CanDropPassengers(station))
            {
                List<Transform> seats = station.GetFreeSeats();
                List<Passenger> dropPassengers = Passengers.GetDropOffPassengers(station.CatColor, seats.Count);

                for (int i = 0; i < dropPassengers.Count; i++)
                {
                    Passengers.RemovePassenger(dropPassengers[i]);
                    AssignPassenger(dropPassengers[i], seats[i]);
                    yield return wait;
                }

                station.UpdatePassengers(dropPassengers);
            }

            List<Transform> pickupSeats = Passengers.GetFreeSeats();
            List<Passenger> pickPassengers = station.GetPickupPassengers(_catColor, pickupSeats.Count);

            for (int i = 0; i < pickPassengers.Count; i++)
            {
                station.RemovePassenger(pickPassengers[i]);
                Passengers.AddPassenger(pickPassengers[i], pickupSeats[i]);
                AssignPassenger(pickPassengers[i], pickupSeats[i]);
                yield return wait;
            }

            station.ClearCurrentCar();

            FinishSortingIfComplete();
            IsSorting = false;
        }

        private void AssignPassenger(Passenger passenger, Transform parent)
        {
            passenger.transform.SetParent(parent, false);
            passenger.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            passenger.transform.localScale = Vector3.one;
        }
    }
}
