using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ShuffleCats.Passengers;
using ShuffleCats.Sorting;

namespace ShuffleCats.Car.Sorting
{
    public sealed class PassengerTracker
    {
        private readonly SeatTracker Seats = new ();
        private List<Passenger> _wrongPassengers;
        private List<Passenger> _rightPassengers;
        private List<Transform> _holdPoints;
        private List<CatColor> _wrongPassengersColors;

        public int RightPassengerCount => _rightPassengers.Count;

        public IReadOnlyList<Passenger> WrongPassengers => _wrongPassengers;

        public int[] CopyWrongPassengerColors()
        {
            int[] colors = new int[_wrongPassengers.Count];

            for (int i = 0; i < colors.Length; i++)
                colors[i] = (int)_wrongPassengers[i].CatColor;

            return colors;
        }

        public void Initialize(List<Passenger> passengers, List<Transform> holdPoints)
        {
            _wrongPassengers = new ();
            _wrongPassengersColors = new ();
            InitializeWrongPassengers(passengers);

            _holdPoints = holdPoints;
            _rightPassengers = new (holdPoints.Count);
            Seats.Initialize(_wrongPassengers, _holdPoints);
        }

        public List<Transform> GetFreeSeats() => Seats.GetFreeSeats();

        public void AddPassenger(Passenger passenger, Transform holdPoint)
        {
            Seats.AddPassenger(passenger, holdPoint);
            _rightPassengers.Add(passenger);
        }

        public void RemovePassenger(Passenger passenger)
        {
            Seats.RemovePassenger(passenger);
            _wrongPassengers.Remove(passenger);
            RemoveColorIfAbsent(passenger.CatColor);
        }

        public List<Passenger> GetDropOffPassengers(CatColor catColor, int count)
        {
            if (_wrongPassengers.Count == 0 || count <= 0)
                return new List<Passenger>();

            CatColor color = catColor == CatColor.Uncolored ? _wrongPassengers[0].CatColor : catColor;
            return GetPassengersByColor(color, count);
        }

        public bool HasPassengersToSort()
        {
            return _wrongPassengers.Count > 0 || _rightPassengers.Count < _holdPoints.Count;
        }

        public bool HasFreeSeats()
        {
            int seatsCount = _holdPoints.Count - _rightPassengers.Count - _wrongPassengers.Count;
            return seatsCount > 0;
        }

        public bool HavePassengerInColor(CatColor catColor)
        {
            return _wrongPassengers.Any(passenger => passenger.CatColor == catColor);
        }

        public IReadOnlyList<CatColor> WrongPassengerColors => _wrongPassengersColors;

        private List<Passenger> GetPassengersByColor(CatColor color, int count)
        {
            var passengers = new List<Passenger>();

            for (int i = 0; i < _wrongPassengers.Count && passengers.Count < count; i++)
            {
                Passenger passenger = _wrongPassengers[i];

                if (passenger.CatColor == color)
                    passengers.Add(passenger);
            }

            return passengers;
        }

        private void InitializeWrongPassengers(List<Passenger> passengers)
        {
            for (int i = 0; i < passengers.Count; i++)
            {
                _wrongPassengers.Add(passengers[i]);
                AddColorIfMissing(passengers[i].CatColor);
            }
        }

        private void AddColorIfMissing(CatColor passengerColor)
        {
            if (_wrongPassengersColors.Contains(passengerColor))
                return;

            _wrongPassengersColors.Add(passengerColor);
        }

        private void RemoveColorIfAbsent(CatColor passengerColor)
        {
            if (HavePassengerInColor(passengerColor))
            {
                return;
            }

            _wrongPassengersColors.Remove(passengerColor);
        }
    }
}
