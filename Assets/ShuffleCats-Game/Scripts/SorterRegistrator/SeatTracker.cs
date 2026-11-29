using System.Collections.Generic;
using UnityEngine;
using ShuffleCats.Passengers;

namespace ShuffleCats.Sorting
{
    public sealed class SeatTracker
    {
        private List<(Transform HoldPoint, Passenger Passenger)> _seats;

        public void AddPassenger(Passenger passenger, Transform holdPoint)
        {
            int seatIndex = _seats.FindIndex(seat => seat.HoldPoint == holdPoint);
            _seats[seatIndex] = new (_seats[seatIndex].HoldPoint, passenger);
        }

        public void RemovePassenger(Passenger passenger)
        {
            int seatIndex = _seats.FindIndex(seat => seat.Passenger == passenger);
            _seats[seatIndex] = new (_seats[seatIndex].HoldPoint, null);
        }

        public List<Transform> GetFreeSeats()
        {
            List<Transform> seats = new ();

            for (int i = 0; i < _seats.Count; i++)
            {
                if (_seats[i].Passenger == null)
                {
                    seats.Add(_seats[i].HoldPoint);
                }
            }

            return seats;
        }

        public void Initialize(List<Passenger> passengers, List<Transform> holdPoints)
        {
            _seats = new ();

            for (int i = 0; i < holdPoints.Count; i++)
            {
                Passenger passenger = passengers?[i];
                _seats.Add((holdPoints[i], passenger));
            }
        }
    }
}
