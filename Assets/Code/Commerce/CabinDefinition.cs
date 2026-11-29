using UnityEngine;
namespace TravelApp
{
    [CreateAssetMenu(menuName="Travel App/Database/Cabin")]
    public sealed class CabinDefinition : ScriptableObject
    {
        public string displayName;
        [Min(0.01f)] public float fareMultiplier = 1;
        public bool refundable;
        [Min(0)] public int changeFee;
        [Range(1,14)] public int seatRows = 14;
        public string seatLetters = "ABCDEF";
    }
}
