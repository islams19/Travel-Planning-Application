using System;
using System.Collections.Generic;
using System.Linq;
using TravelApp;

// The map uses the same Product objects as Search, never a second venue/price list.
public static class ProductMapCatalog
{
    public static bool HasLocation(Product p) => p!=null && p.showOnMap &&
        !double.IsNaN(p.latitude) && !double.IsInfinity(p.latitude) && p.latitude>=-90 && p.latitude<=90 &&
        !double.IsNaN(p.longitude) && !double.IsInfinity(p.longitude) && p.longitude>=-180 && p.longitude<=180;
    public static IReadOnlyList<Product> Find(TravelCatalog catalog,ProductType? category=null) => catalog.products
        .Where(p=>p!=null && p.available && p.productType!=ProductType.Flight && HasLocation(p) && (!category.HasValue || p.productType==category))
        .OrderBy(p=>p.location,StringComparer.OrdinalIgnoreCase).ThenBy(p=>p.productName,StringComparer.OrdinalIgnoreCase).ToList().AsReadOnly();
}
