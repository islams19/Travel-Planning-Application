using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static DateSelectionPage;
using UIButton = UnityEngine.UI.Button;

public sealed class TravelSettingsPage : MonoBehaviour
{
    static readonly Color Blue = new Color32(47, 80, 247, 255), Pale = new Color32(235, 240, 255, 255),
        Ink = new Color32(29, 40, 59, 255), Muted = new Color32(96, 113, 139, 255);
    readonly Dictionary<string, UIButton> cabins = new Dictionary<string, UIButton>();
    TMP_Text travelers, status;
    UIButton minus, plus;

    public void Build(DateSelectionPage style)
    {
        var background = GetComponent<Image>();
        if (background != null)
        {
            background.sprite = null;
            background.type = Image.Type.Simple;
            background.color = new Color32(245, 247, 250, 255);
            background.raycastTarget = false;
        }
        var panel = style.Panel("Travel preferences", transform, 40, 28, 1416, 522);
        Text("Settings heading", panel, 28, 24, 1360, 44, "Travel preferences", 29, Ink, true, TextAlignmentOptions.Left);
        Text("Settings guidance", panel, 28, 80, 1360, 60,
            "Set your usual flight options. These defaults apply when you start a new session.", 21, Muted, false, TextAlignmentOptions.Left);
        Text("Default travelers label", panel, 28, 170, 650, 40, "Default travelers", 23, Ink, true, TextAlignmentOptions.Left);
        minus = style.Control("Fewer default travelers", panel, 28, 228, 58, 52, "−", Pale, Blue, 26);
        travelers = Text("Default travelers value", panel, 102, 228, 100, 52, "", 25, Ink, true);
        plus = style.Control("More default travelers", panel, 218, 228, 58, 52, "+", Pale, Blue, 26);
        minus.onClick.AddListener(() => { TravelPreferences.SetTravelers(TravelPreferences.Travelers - 1); Refresh(); });
        plus.onClick.AddListener(() => { TravelPreferences.SetTravelers(TravelPreferences.Travelers + 1); Refresh(); });
        Text("Default cabin label", panel, 28, 320, 1360, 40, "Default cabin", 23, Ink, true, TextAlignmentOptions.Left);
        var choices = FlightResultsPage.CabinChoices;
        float width = (1360f - (choices.Count - 1) * 16) / choices.Count;
        for (int i = 0; i < choices.Count; i++)
        {
            string cabin = choices[i];
            var button = style.Control("Default cabin " + cabin, panel, 28 + i * (width + 16), 380, width, 56, cabin, Pale, Blue, 21);
            button.onClick.AddListener(() => { TravelPreferences.SetCabin(cabin); Refresh(); });
            cabins.Add(cabin, button);
        }
        status = Text("Preferences status", transform, 40, 584, 1416, 40, "", 20, Muted, false, TextAlignmentOptions.Left);
        style.Control("Reset travel preferences", transform, 40, 654, 320, 56, "Reset defaults", Pale, Blue, 21)
            .onClick.AddListener(() => { TravelPreferences.Reset(); Refresh(); });
        Refresh();
    }

    void OnEnable() { if (travelers != null) Refresh(); }
    void Refresh()
    {
        travelers.text = TravelPreferences.Travelers.ToString();
        minus.interactable = TravelPreferences.Travelers > 1;
        plus.interactable = TravelPreferences.Travelers < 6;
        foreach (var pair in cabins)
        {
            bool selected = pair.Key == TravelPreferences.Cabin;
            pair.Value.targetGraphic.color = selected ? Blue : Pale;
            pair.Value.GetComponentInChildren<TMP_Text>().color = selected ? Color.white : Blue;
        }
        status.text = "Preferences are saved automatically on this device.";
    }
}
