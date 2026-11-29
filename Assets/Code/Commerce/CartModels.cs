using System;
using System.Collections.Generic;
using System.Linq;
namespace TravelApp
{
    [Serializable] public sealed class JourneyCartLine
    {
        public string id, productId, title, location, startDate, endDate, details, flightKey, sourceDraftId;
        public string optionName, timeSlot;
        public ProductType type;
        public ProductPriceUnit priceUnit;
        public int quantity = 1, units = 1;
        public long unitCents;
        public long TotalCents => checked(unitCents * quantity * units);
    }
    [Serializable] public sealed class JourneyReceipt
    {
        public string id, createdUtc;
        public List<JourneyCartLine> items = new List<JourneyCartLine>();
        public long TotalCents => items.Sum(i => i.TotalCents);
    }
}
