using System;
using System.Globalization;
using TravelApp;

internal static class ReceiptPresentation
{
    internal static string Money(long cents) => "$" + (cents / 100m).ToString("N2", CultureInfo.InvariantCulture);
    internal static string Type(ProductType type) => type == ProductType.Hotel ? "STAY" : type == ProductType.Restaurant ? "RESTAURANT" : type == ProductType.Experience ? "ACTIVITY" : "FLIGHT";
    internal static string Day(string value) => ProductQuery.Date(value, out var date) ? date.ToString("MMM d, yyyy", CultureInfo.InvariantCulture) : value;
    internal static string Dates(JourneyCartLine item) => item.startDate == item.endDate ? Day(item.startDate) : Day(item.startDate) + " → " + Day(item.endDate);
    internal static string Purchased(string value) => DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var date)
        ? date.ToLocalTime().ToString("MMM d, yyyy · h:mm tt", CultureInfo.InvariantCulture) : value;
    internal static string Quantity(JourneyCartLine item)
    {
        if (item.type == ProductType.Flight) return "Flight booking · " + Money(item.unitCents);
        if (item.priceUnit == ProductPriceUnit.Night)
            return item.quantity + (item.quantity == 1 ? " room" : " rooms") + " × " + item.units + (item.units == 1 ? " night" : " nights") + " × " + Money(item.unitCents);
        if (item.priceUnit == ProductPriceUnit.Person)
            return item.quantity + (item.quantity == 1 ? " person" : " people") + " × " + Money(item.unitCents);
        return item.quantity + (item.quantity == 1 ? " booking" : " bookings") + " × " + Money(item.unitCents);
    }
    internal static string Details(JourneyCartLine item) => (item.details ?? "").Replace("<b>", "").Replace("</b>", "");
}
