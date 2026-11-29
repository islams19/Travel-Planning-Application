using UnityEngine;
namespace TravelApp
{
    [CreateAssetMenu(menuName="Travel App/Database/Flight")]
    public sealed class FlightDefinition : ScriptableObject
    {
        [Tooltip("Permanent identity used by saved trips. Do not change after release.")]
        public string id;
        public string airlineCode, airlineName;
        [Tooltip("Local departure time, for example 8:30 PM.")]
        public string departure;
        [Min(0)] public int economyFare;
        public int scheduleNumber;
        [Range(0,2)] public int stops;
        [Min(0.1f)] public float durationFactor = 1;
        [Min(0)] public int layoverMinutes = 80;
        public bool carryOnIncluded = true;
        [Min(0)] public int checkedBagsIncluded, checkedBagFee;
        public string shortHaulAircraft, longHaulAircraft;
        public string departureTerminal, arrivalTerminal;
        public bool wifiAvailable;
    }
}
