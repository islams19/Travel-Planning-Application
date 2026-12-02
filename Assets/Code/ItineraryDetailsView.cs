using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One presentation of the existing itinerary model, shared by Results and Review.
public static class ItineraryDetailsView
{
    static readonly Color Ink=new Color32(29,40,59,255),Muted=new Color32(96,113,139,255),Secondary=new Color32(71,85,105,255),
        Blue=new Color32(47,80,247,255),Pale=new Color32(235,240,255,255),Rail=new Color32(203,213,225,255);
    // routeInTitle: the caller's panel title already names the whole route, so the summary leads with the date.
    public static float Build(DateSelectionPage style,RectTransform parent,float width,FlightResultsPage.Flight flight,string cabin,int fare,int passengers,IReadOnlyList<IReadOnlyList<string>> seats=null,PassengerParty party=null,bool routeInTitle=false)
    {
        TMP_Text Label(Transform p,string name,float x,float y,float w,float h,string text,float size=20,bool bold=false,Color? color=null)
        {
            var t=DateSelectionPage.Text(name,p,x,y,w,h,text,size,color??Ink,bold,TextAlignmentOptions.TopLeft);
            t.textWrappingMode=TextWrappingModes.Normal;if(t.font==null)t.font=TMP_Settings.defaultFontAsset;return t;
        }
        // Sizes a wrapping label to its text and returns the height it now takes.
        float Fit(TMP_Text t,float w,float min)
        {float h=Mathf.Max(min,t.GetPreferredValues(t.text,w,0).y+6);t.rectTransform.sizeDelta=new Vector2(w,h);return h;}
        void Resize(RectTransform surface,float h){((RectTransform)surface.parent).sizeDelta=new Vector2(width,h);surface.sizeDelta=new Vector2(width-3,h-3);}
        float inner=width-48,y=0;
        var first=flight.Segments.First();var last=flight.Segments.Last();
        string date=first.TravelDate.ToString("ddd, MMM d, yyyy",System.Globalization.CultureInfo.InvariantCulture);
        string stops=flight.Stops==0?"Nonstop":flight.Stops==1?"1 stop":flight.Stops+" stops";

        // Summary: date and total time first; stops, cabin and (before selection) the seats note once for the whole trip.
        var summary=style.Shape("Itinerary summary",parent,0,y,width,100,Pale,2);
        var head=Label(summary,"Summary route",24,18,inner,32,(routeInTitle?"":first.OriginCode+" → "+last.DestinationCode+" · ")+date+" · "+FlightResultsPage.DurationLabel(flight.DurationMinutes)+" total",23,true);
        float sy=18+Fit(head,inner,32)+4;
        var sub=Label(summary,"Summary travel",24,sy,inner,28,stops+" · "+cabin+(seats==null?" · Seats are chosen after selecting this itinerary":""),20,false,Secondary);
        sy+=Fit(sub,inner,28)+16;summary.sizeDelta=new Vector2(width,sy);y+=sy+18;

        for(int i=0;i<flight.Segments.Count;i++)
        {
            var s=flight.Segments[i];
            var from=TravelApp.FlightMap.TravelLocationCatalog.Find(s.OriginCode);var to=TravelApp.FlightMap.TravelLocationCatalog.Find(s.DestinationCode);
            var card=style.Panel("Flight segment "+(i+1),parent,0,y,width,400);
            float cy=18;
            Label(card,"Segment route",24,cy,inner,32,$"Flight {i+1} · {s.OriginCode} → {s.DestinationCode}",23,true);cy+=36;
            var identity=Label(card,"Flight identity",24,cy,inner,28,$"{s.Airline} · {s.FlightNumber}",20,false,Secondary);cy+=Fit(identity,inner,28)+18;

            // Timeline: departure dot, a rail with flight time and aircraft, arrival dot.
            float tx=64,tw=inner-(tx-24),dotX=26,departTop=cy;
            TMP_Text Time(string name,string value){var t=Label(card,name,tx,cy,tw,34,value,26,true);t.textWrappingMode=TextWrappingModes.NoWrap;t.enableAutoSizing=true;t.fontSizeMin=20;t.fontSizeMax=26;return t;}
            Time("Local departure",s.DepartureLabel);cy+=38;
            var fromLabel=Label(card,"Departure airport",tx,cy,tw,28,$"{from?.city} ({s.OriginCode}) · {from?.airport} · {s.DepartureTerminal}",20,false,Secondary);cy+=Fit(fromLabel,tw,28)+14;
            var inFlight=Label(card,"Aircraft and cabin",tx,cy,tw,28,$"{FlightResultsPage.DurationLabel(s.DurationMinutes)} flight · {s.AircraftType}",20,false,Muted);cy+=Fit(inFlight,tw,28)+14;
            float arriveTop=cy;
            Time("Local arrival",s.ArrivalLabel);cy+=38;
            var toLabel=Label(card,"Arrival airport",tx,cy,tw,28,$"{to?.city} ({s.DestinationCode}) · {to?.airport} · {s.ArrivalTerminal}",20,false,Secondary);cy+=Fit(toLabel,tw,28)+18;
            var rail=style.Shape("Timeline rail",card,dotX+6,departTop+26,2,arriveTop-departTop-16,Rail);rail.GetComponent<Image>().sprite=null;rail.SetAsFirstSibling();
            style.Shape("Departure dot",card,dotX,departTop+10,14,14,Blue);
            style.Shape("Arrival dot",card,dotX,arriveTop+10,14,14,Blue);

            var amenities=Label(card,"Configured amenities",24,cy,inner,28,"Amenities · "+string.Join(" · ",s.Amenities),20,false,Secondary);cy+=Fit(amenities,inner,28);
            if(seats!=null)
            {
                cy+=10;
                var assigned=Label(card,"Seat assignments",24,cy,inner,28,string.Join(" · ",seats[i].Select((seat,t)=>$"Traveler {t+1}: Seat {seat}")),20,true);
                cy+=Fit(assigned,inner,28);
            }
            float height=cy+22;Resize(card,height);y+=height+18;
            if(i<flight.Layovers.Count)
            {
                var stop=flight.Layovers[i];var connection=style.Shape("Layover "+(i+1),parent,0,y,width,72,Pale,2);
                Label(connection,"Layover information",24,20,inner,36,stop.Description,21,true,Blue);y+=90;
            }
        }

        var baggage=style.Panel("Baggage and fare",parent,0,y,width,250);
        float by=18;
        Label(baggage,"Baggage heading",24,by,inner,30,"Baggage",23,true);by+=40;
        var allowances=Label(baggage,"Baggage allowances",24,by,inner,28,flight.Baggage.Summary,20);by+=Fit(allowances,inner,28)+14;
        var fareSummary=Label(baggage,"Fare summary",24,by,inner,52,$"{cabin} · ${fare:N0} per adult\nEstimated total ${(party?.TotalFare(fare)??fare*passengers):N0} · {passengers} traveler{(passengers==1?"":"s")}",20,true);by+=Fit(fareSummary,inner,52)+14;
        var policy=Label(baggage,"Baggage policy note",24,by,inner,28,FlightResultsPage.BaggageAllowance.PolicyNote,18,false,Secondary);by+=Fit(policy,inner,28)+20;
        Resize(baggage,by);y+=by+18;
        var note=Label(parent,"Illustrative details",0,y,width,76,"Airport-local times. Day offsets use each airport’s local calendar date.\nAircraft, terminals and amenities are illustrative, not airline guarantees.",18,false,Secondary);
        y+=Fit(note,width,40)+48;
        parent.sizeDelta=new Vector2(0,y);return y;
    }
    public static void Clear(Transform root)
    {foreach(Transform child in root){child.gameObject.SetActive(false);UnityEngine.Object.Destroy(child.gameObject);}}
}
