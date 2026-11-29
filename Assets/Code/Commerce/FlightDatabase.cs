using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace TravelApp
{
    [CreateAssetMenu(menuName="Travel App/Database/Flight Database")]
    public sealed class FlightDatabase : ScriptableObject
    {
        public List<FlightDefinition> flights = new List<FlightDefinition>();
        public List<CabinDefinition> cabins = new List<CabinDefinition>();
        public static FlightDatabase Load() => Resources.Load<FlightDatabase>("FlightDatabase") ??
            throw new InvalidOperationException("Missing Resources/FlightDatabase.asset.");
        public CabinDefinition Cabin(string name) => cabins.FirstOrDefault(c => c != null && c.displayName == name) ?? cabins[0];
    }
}
