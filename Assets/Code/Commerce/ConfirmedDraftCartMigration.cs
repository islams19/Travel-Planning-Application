using System;
using System.Linq;
using System.Globalization;
namespace TravelApp
{
    // Reads confirmed legacy snapshots; incomplete plans are preserved but are not bookings.
    internal static class ConfirmedDraftCartMigration
    {
        internal static JourneyCartLine Line(TripDraft draft)
        {
            if (!draft.NeedsPayment) return null;
            var database = FlightDatabase.Load();
            FlightDefinition Record(TripDraft.Leg leg) => database.flights.FirstOrDefault(f => f != null &&
                (!string.IsNullOrEmpty(leg.itineraryId) ? f.id == leg.itineraryId : f.airlineCode == leg.airlineCode && f.stops == 0));
            var outbound = Record(draft.outbound);
            var inbound = draft.oneWay ? null : Record(draft.inbound);
            if (outbound == null || !draft.oneWay && inbound == null) return null;
            string start = draft.Departure.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string returning = draft.oneWay ? null : draft.Return.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string Details(TripDraft.Leg leg, FlightDefinition record) => record.airlineName + " · " + record.id + "\n" +
                (leg.segments != null && leg.segments.Length > 0
                    ? string.Join("\n", leg.segments.Select(segment => segment.originCode + " → " + segment.destinationCode +
                        " · " + segment.flightNumber + " · Seats " + string.Join(", ", segment.seats)))
                    : "Seats " + string.Join(", ", leg.seats));
            return new JourneyCartLine
            {
                id = Guid.NewGuid().ToString("N"), type = ProductType.Flight, sourceDraftId = draft.id,
                title = draft.origin + " → " + draft.destination, location = draft.destination,
                startDate = start, endDate = returning ?? start,
                flightKey = outbound.id + ":" + start + ":" + inbound?.id + ":" + returning + ":" + draft.origin + ":" + draft.destination,
                quantity = 1, units = 1,
                unitCents = ((long)draft.outbound.farePerTraveler + (draft.oneWay ? 0 : draft.inbound.farePerTraveler)) * draft.passengers * 100L,
                details = draft.passengers + " traveler(s) · " + draft.cabin + "\n" + start + "\n" + Details(draft.outbound, outbound) +
                    (draft.oneWay ? "" : "\nReturn · " + returning + "\n" + Details(draft.inbound, inbound))
            };
        }
    }
}
