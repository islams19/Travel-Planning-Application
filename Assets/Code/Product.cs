using UnityEngine;

public enum ProductType
{
    Hotel,
    Flight,
    Restaurant,
    Experience
}

[CreateAssetMenu(
    fileName = "NewProduct",
    menuName = "Travel App/Product"
)]
public class Product : ScriptableObject
{
    [Tooltip("Stable ID assigned from the asset GUID by the catalog builder.")]
    public string id;

    [Header("Basic Information")]
    public string productName;

    [TextArea]
    public string description;

    public ProductType productType;

    [Header("Image")]

    public Sprite productImage;

    [Header("Booking Information")]
    public string location;

    [Tooltip("USD per booking, person, or room-night as selected below.")]
    public float price;
    public ProductPriceUnit priceUnit;

    [Range(0, 5)]
    public float rating;

    public bool available = true;

    [Header("World Map")]
    [Tooltip("Enable when this product has an authored map location. Does not affect search availability.")]
    public bool showOnMap;
    public double latitude;
    public double longitude;
    [Tooltip("Clarify whether the pin is an approximate demo location or an exact venue.")]
    public string mapLocationNote;

    [Header("Category Filters")]
    [Tooltip("Property type for stays, cuisine for restaurants, or activity type.")]
    public string categoryLabel;
    public string[] features = System.Array.Empty<string>();
    public string mealType;
    public string difficulty;
    [Min(0)] public int durationMinutes;

    [Header("Booking Choices")]
    public ProductBookingOption[] bookingOptions = System.Array.Empty<ProductBookingOption>();
    [Tooltip("Available reservation or start times in 24-hour HH:mm format.")]
    public string[] startTimes = System.Array.Empty<string>();

    [Header("Availability Dates")]
    public TravelDate startDate;
    public TravelDate endDate;
}
public enum ProductPriceUnit { Booking, Person, Night }

[System.Serializable]
public sealed class ProductBookingOption
{
    public string name;
    [Min(0)] public float surchargePerUnit;
}
