using System.Linq;
using UnityEngine;

// Small device preferences; booking products and cabin definitions still come from object assets.
public static class TravelPreferences
{
    public const string TravelersKey = "TravelApp.DefaultTravelers";
    public const string CabinKey = "TravelApp.DefaultCabin";
    public static int Travelers => Mathf.Clamp(PlayerPrefs.GetInt(TravelersKey, 1), 1, 6);
    public static string Cabin
    {
        get
        {
            var choices = FlightResultsPage.CabinChoices;
            string stored = PlayerPrefs.GetString(CabinKey, choices[0]);
            return choices.Contains(stored) ? stored : choices[0];
        }
    }
    public static void SetTravelers(int count)
    {
        PlayerPrefs.SetInt(TravelersKey, Mathf.Clamp(count, 1, 6));
        PlayerPrefs.Save();
    }
    public static void SetCabin(string cabin)
    {
        if (!FlightResultsPage.CabinChoices.Contains(cabin)) return;
        PlayerPrefs.SetString(CabinKey, cabin);
        PlayerPrefs.Save();
    }
    public static void Reset()
    {
        PlayerPrefs.DeleteKey(TravelersKey);
        PlayerPrefs.DeleteKey(CabinKey);
        PlayerPrefs.Save();
    }
}
