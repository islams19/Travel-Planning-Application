using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

// Taken seats vary per flight, so flow tests pick open seats instead of hard-coding 1A/1B.
static class SeatTestData
{
    static readonly MethodInfo Unavailable=typeof(SeatSelectionPage).GetMethod("IsUnavailable",BindingFlags.Instance|BindingFlags.NonPublic);
    static bool IsOpen(SeatSelectionPage page,string code,int segment)=>!(bool)Unavailable.Invoke(page,new object[]{code,segment});
    // Seat codes on the current map, front to back, left to right.
    static string[] Codes(SeatSelectionPage page)=>page.GetComponentsInChildren<UnityEngine.UI.Button>()
        .Select(b=>b.name).Where(n=>Regex.IsMatch(n,@"^Seat \d+[A-F]$")).Select(n=>n.Substring(5)).Distinct()
        .OrderBy(c=>int.Parse(c.Substring(0,c.Length-1))).ThenBy(c=>c[c.Length-1]).ToArray();
    public static string[] Open(SeatSelectionPage page,int segment,int count)=>Codes(page).Where(c=>IsOpen(page,c,segment)).Take(count).ToArray();
    // Seats open on every flight segment of the page's current leg.
    public static string[] OpenOnEverySegment(SeatSelectionPage page,int count)=>Codes(page)
        .Where(c=>Enumerable.Range(0,page.CurrentBooking.SegmentSeats.Count).All(s=>IsOpen(page,c,s))).Take(count).ToArray();
    public static string Taken(SeatSelectionPage page,int segment)=>Codes(page).FirstOrDefault(c=>!IsOpen(page,c,segment));
}
