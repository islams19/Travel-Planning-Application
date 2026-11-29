using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using TravelApp;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UIButton=UnityEngine.UI.Button;
using Object=UnityEngine.Object;

public class TailoredProductSearchTests
{
    class MemoryStore:ISaveStore{public SaveData Load()=>new SaveData();public void Save(SaveData data){}}
    AppServices original,services;SidebarNavigation nav;
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static T Field<T>(object o,string n)=>(T)o.GetType().GetField(n,Private).GetValue(o);
    static UIButton Button(Transform r,string n)=>r.GetComponentsInChildren<UIButton>(true).First(b=>b.name==n&&b.gameObject.activeInHierarchy);
    static void Click(Transform r,string n)=>Button(r,n).onClick.Invoke();
    static void Pointer(UIButton b)
    {
        Canvas.ForceUpdateCanvases();var r=(RectTransform)b.transform;var eventData=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center)),button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(eventData,hits);Assert.IsNotEmpty(hits);Assert.AreEqual(b.gameObject,ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject),b.name);
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,eventData,ExecuteEvents.pointerClickHandler);
    }
    [UnitySetUp] public IEnumerator Setup()
    {
        yield return null;original=TravelAppRuntime.Instance.Services;services=new AppServices(Resources.Load<TravelCatalog>("TravelCatalog"),new MemoryStore());
        typeof(TravelAppRuntime).GetProperty("Services").SetValue(TravelAppRuntime.Instance,services);
        yield return SceneManager.LoadSceneAsync("DesktopLayout");yield return null;yield return null;nav=Object.FindFirstObjectByType<SidebarNavigation>();
    }
    IEnumerator Capture(string name)
    {
        string path=Environment.GetEnvironmentVariable("TRAVEL_PREVIEW_DIR");if(!string.IsNullOrEmpty(path)){yield return new WaitForSecondsRealtime(1);ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(path,name+".png"));yield return null;yield return null;}
    }
    [UnityTest] public IEnumerator CategoryFiltersDatesAndChoicesDriveCartAndReceipts()
    {
        foreach(var type in new[]{ProductType.Hotel,ProductType.Restaurant,ProductType.Experience})
        {
            nav.OpenCategory(type);yield return null;var search=Object.FindFirstObjectByType<ProductSearchPage>();
            Assert.IsNotEmpty(search.Results);yield return Capture("tailored-"+type);
            Pointer(Button(search.transform,"Catalog filters"));yield return null;
            string category=type==ProductType.Hotel?"Property type":type==ProductType.Restaurant?"Cuisine":"Activity type";
            Pointer(Button(search.transform,"Filter "+category));Assert.IsTrue(search.Results.All(p=>p.categoryLabel==search.Criteria.Category));
            if(type==ProductType.Experience){Pointer(Button(search.transform,"Filter Difficulty"));Assert.IsTrue(search.Results.All(p=>p.difficulty==search.Criteria.Difficulty));}
            if(type==ProductType.Restaurant){Pointer(Button(search.transform,"Filter Meal"));Assert.IsTrue(search.Results.All(p=>p.mealType==search.Criteria.Meal));}
            yield return Capture("tailored-filters-"+type);
            Pointer(Button(search.transform,"Clear product filters"));yield return null;
            Pointer(Button(search.transform,"Catalog start date"));yield return null;
            var calendar=Field<DateSelectionPage>(search,"calendar");var date=DateTime.Today.AddDays(10);
            typeof(DateSelectionPage).GetMethod("RestoreDates",Private).Invoke(calendar,new object[]{(DateTime?)date,(DateTime?)(type==ProductType.Hotel?date.AddDays(2):date),type!=ProductType.Hotel});
            Pointer(Button(calendar.transform,"Confirm Dates"));yield return null;
            Assert.AreEqual(date,search.Criteria.Start);Assert.IsTrue(search.Results.All(p=>ProductSearch.Covers(p,date,search.Criteria.End.Value)));
            Pointer(Button(search.transform,"Catalog quantity"));Assert.AreEqual(2,search.Criteria.Quantity);yield return null;
            var p=search.Results.First();Pointer(Button(search.transform,"Choose "+p.id));yield return null;
            var shop=Object.FindFirstObjectByType<TravelShopPage>();Assert.AreEqual("2",shop.GetComponentsInChildren<TMP_InputField>().Single(f=>f.name=="Product quantity").text);
            Pointer(Button(shop.transform,"Product booking option"));if(type!=ProductType.Hotel)Pointer(Button(shop.transform,"Product start time"));
            yield return Capture("tailored-booking-"+type);
            Pointer(Button(shop.transform,"Add product to cart"));yield return null;
            var line=services.Cart.Items.Single(i=>i.productId==p.id);Assert.AreEqual(p.bookingOptions[1].name,line.optionName);
            if(type!=ProductType.Hotel)Assert.AreEqual(p.startTimes[1],line.timeSlot);
            int units=p.priceUnit==ProductPriceUnit.Night?2:1;Assert.AreEqual(ProductBookingChoices.UnitCents(p,p.bookingOptions[1].name)*2*units,line.TotalCents);
        }
        var checkout=Object.FindFirstObjectByType<TravelShopPage>();Click(checkout.transform,"Review shared payment");Click(checkout.transform,"Approve simulated payment");
        Assert.AreEqual(3,services.Cart.History[0].items.Count);Assert.IsTrue(services.Cart.History[0].items.All(i=>!string.IsNullOrEmpty(i.optionName)));
    }
    [UnityTest] public IEnumerator SeatScreenAddsFlightDirectlyWithRealPointerClick()
    {
        nav.SearchExploreDestination("HND");var date=DateTime.Today.AddDays(12);var dates=Field<DateSelectionPage>(nav,"datePage");
        typeof(DateSelectionPage).GetMethod("RestoreDates",Private).Invoke(dates,new object[]{(DateTime?)date,(DateTime?)null,true});
        typeof(SidebarNavigation).GetMethod("ShowFlightResults",Private).Invoke(nav,new object[]{date,(DateTime?)null});
        var flights=Field<FlightResultsPage>(nav,"flightResults");var choices=Field<List<FlightResultsPage.Flight>>(flights,"flights");var flight=choices.First(f=>f.Stops==1);
        Click((Transform)flight.GetType().GetProperty("CardView",Private).GetValue(flight),"Select");var seats=Field<SeatSelectionPage>(nav,"seatPage");
        for(int i=0;i<seats.CurrentBooking.Flight.Segments.Count;i++){seats.SelectSegment(i);Click(seats.transform,"Seat 1A");}
        var scroll=seats.GetComponentInChildren<UnityEngine.UI.ScrollRect>();scroll.verticalNormalizedPosition=1;yield return null;
        var button=Button(seats.transform,"Confirm Seat");Assert.AreEqual("Add to Cart",button.GetComponentInChildren<TMP_Text>().text);yield return Capture("seat-add-to-cart");
        Pointer(button);yield return null;Assert.AreEqual(1,services.Cart.Items.Count);Assert.IsNotNull(Object.FindFirstObjectByType<TravelShopPage>());
        StringAssert.Contains("1A",services.Cart.Items[0].details);
    }
    [UnityTearDown] public IEnumerator Cleanup(){if(original!=null)typeof(TravelAppRuntime).GetProperty("Services").SetValue(TravelAppRuntime.Instance,original);yield return null;}
}
