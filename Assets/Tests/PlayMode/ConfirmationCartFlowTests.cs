using System;
using System.IO;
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
using UIButton = UnityEngine.UI.Button;
using Object = UnityEngine.Object;

public class ConfirmationCartFlowTests
{
    class MemoryStore : ISaveStore
    {
        public bool fail; public string json;
        public SaveData Load() => json == null ? new SaveData() : JsonUtility.FromJson<SaveData>(json);
        public void Save(SaveData data) { if(fail)throw new IOException();json=JsonUtility.ToJson(data); }
    }
    const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
    AppServices original, services; MemoryStore store; SidebarNavigation nav;
    bool hadTravelers,hadCabin;int previousTravelers;string previousCabin;
    static T Field<T>(object o,string n)=>(T)o.GetType().GetField(n,Private).GetValue(o);
    static void Invoke(object o,string n,params object[] a)=>o.GetType().GetMethod(n,Private).Invoke(o,a);
    static UIButton Find(Transform root,string name)=>root.GetComponentsInChildren<UIButton>(true).First(b=>b.name==name&&b.gameObject.activeInHierarchy);
    static void Click(Transform root,string name)=>Find(root,name).onClick.Invoke();
    static void PointerClick(UIButton button)
    {
        Assert.IsTrue(button.interactable);
        Canvas.ForceUpdateCanvases();var rect=(RectTransform)button.transform;
        var pointer=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center))};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
        Assert.IsNotEmpty(hits);Assert.AreEqual(button.gameObject,ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject),button.name+" must be clickable");
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,ExecuteEvents.pointerClickHandler);
    }
    [UnitySetUp] public IEnumerator Setup()
    {
        hadTravelers=PlayerPrefs.HasKey(TravelPreferences.TravelersKey);previousTravelers=PlayerPrefs.GetInt(TravelPreferences.TravelersKey);
        hadCabin=PlayerPrefs.HasKey(TravelPreferences.CabinKey);previousCabin=PlayerPrefs.GetString(TravelPreferences.CabinKey);
        TravelPreferences.Reset();yield return null;
        var runtime=TravelAppRuntime.Instance;original=runtime.Services;store=new MemoryStore();
        services=new AppServices(Resources.Load<TravelCatalog>("TravelCatalog"),store);
        typeof(TravelAppRuntime).GetProperty("Services").SetValue(runtime,services);
        services.Accounts.Register("confirmed","confirmed@example.com","test-pass");
        yield return SceneManager.LoadSceneAsync("DesktopLayout");yield return null;yield return null;
        nav=Object.FindFirstObjectByType<SidebarNavigation>();
    }
    IEnumerator Capture(string name)
    {
        string path=Environment.GetEnvironmentVariable("TRAVEL_PREVIEW_DIR");
        if(!string.IsNullOrEmpty(path)){yield return new WaitForSecondsRealtime(1);ScreenCapture.CaptureScreenshot(Path.Combine(path,name+".png"));yield return null;yield return null;}
    }
    [UnityTest] public IEnumerator EveryAuthoredProductCanBeConfirmedFromSearchAndReconfirmed()
    {
        Assert.IsFalse(nav.GetComponentInParent<Canvas>().GetComponentsInChildren<UIButton>(true).Any(b=>b.name=="Save for Later"));
        foreach(var product in services.Catalog.products.Where(p=>p!=null&&p.available&&p.productType!=ProductType.Flight))
        {
            nav.OpenCategory(product.productType);var shop=Object.FindFirstObjectByType<TravelShopPage>();
            Assert.AreEqual("Search name or destination",shop.GetComponentInChildren<TMP_InputField>().placeholder.GetComponent<TMP_Text>().text);
            Click(shop.transform,"Choose "+product.id);yield return null;
            var confirm=Find(shop.transform,"Add product to cart");Assert.AreEqual("Add to Cart",confirm.GetComponentInChildren<TMP_Text>().text);
            PointerClick(confirm);yield return null;
            Assert.IsTrue(services.Cart.Items.Any(i=>i.productId==product.id),product.productName);
            string itemId=services.Cart.Items.Single(i=>i.productId==product.id).id;
            nav.OpenProduct(product);shop.GetComponentsInChildren<TMP_InputField>().Single(f=>f.name=="Product quantity").text="2";yield return null;
            PointerClick(Find(shop.transform,"Add product to cart"));yield return null;
            Assert.AreEqual(1,services.Cart.Items.Count(i=>i.productId==product.id));
            Assert.AreEqual(itemId,services.Cart.Items.Single(i=>i.productId==product.id).id);
            Assert.AreEqual(2,services.Cart.Items.Single(i=>i.productId==product.id).quantity);
        }
        yield return Capture("streamlined-checkout");
        var checkout=Object.FindFirstObjectByType<TravelShopPage>();
        long total=services.Cart.TotalCents;int count=services.Cart.Items.Count;
        PointerClick(Find(checkout.transform,"Review shared payment"));yield return null;PointerClick(Find(checkout.transform,"Approve simulated payment"));
        Assert.IsEmpty(services.Cart.Items);Assert.AreEqual(total,services.Cart.History[0].TotalCents);Assert.AreEqual(count,services.Cart.History[0].items.Count);yield return null;
        PointerClick(Find(checkout.transform,"Open receipts"));yield return Capture("streamlined-my-trips");
        Assert.IsTrue(checkout.GetComponentsInChildren<TMP_Text>().Any(t=>t.text=="My Trips · Purchase history"));
    }
    static void Select(FlightResultsPage page,string id)
    {
        var flight=Field<List<FlightResultsPage.Flight>>(page,"flights").Single(f=>f.Id==id);
        Click((Transform)flight.GetType().GetProperty("CardView",Private).GetValue(flight),"Select");
    }
    static void Seats(SeatSelectionPage page)
    {
        for(int segment=0;segment<page.CurrentBooking.Flight.Segments.Count;segment++)
        {
            page.SelectSegment(segment);
            foreach(var button in page.GetComponentsInChildren<UIButton>().Where(b=>b.name.StartsWith("Seat ")&&b.interactable).Take(page.CurrentBooking.PassengerCount).ToArray())button.onClick.Invoke();
        }
        Click(page.transform,"Confirm Seat");
    }
    void PrepareFlight(bool round)
    {
        nav.StartNewTrip();nav.SearchExploreDestination("CUN");var date=DateTime.Today.AddDays(20);DateTime? returning=round?date.AddDays(5):(DateTime?)null;
        Invoke(Field<DateSelectionPage>(nav,"datePage"),"RestoreDates",(DateTime?)date,returning,!round);
        Invoke(Field<FlightResultsPage>(nav,"flightResults"),"SetBookingOptions",2,"Business");
        Invoke(nav,"ShowFlightResults",date,returning);Select(Field<FlightResultsPage>(nav,"flightResults"),round?"B6-110":"B6-100");
    }
    static void AssignSeats(SeatSelectionPage page)
    {
        for(int segment=0;segment<page.CurrentBooking.Flight.Segments.Count;segment++)
        {
            page.SelectSegment(segment);
            foreach(var button in page.GetComponentsInChildren<UIButton>().Where(b=>b.name.StartsWith("Seat ")&&b.interactable).Take(page.CurrentBooking.PassengerCount).ToArray())button.onClick.Invoke();
        }
    }
    [UnityTest] public IEnumerator FlightConfirmationRetriesFailedSaveUpdatesSeatsAndSupportsRoundTrips()
    {
        foreach(bool round in new[]{false,true})
        {
            PrepareFlight(round);yield return null;
            var seats=Field<SeatSelectionPage>(nav,"seatPage");var confirm=Find(seats.transform,"Confirm Seat");
            Assert.AreEqual("Add to Cart",confirm.GetComponentInChildren<TMP_Text>().text);Assert.IsFalse(confirm.interactable);
            AssignSeats(seats);yield return null;
            Assert.IsEmpty(services.Cart.Items);store.fail=true;Click(seats.transform,"Confirm Seat");yield return null;
            Assert.IsTrue(seats.gameObject.activeInHierarchy);Assert.IsEmpty(services.Cart.Items);
            StringAssert.Contains("Could not save",seats.GetComponentsInChildren<TMP_Text>().Single(t=>t.name=="Seat status").text);
            store.fail=false;Click(seats.transform,"Confirm Seat");yield return null;
            Assert.AreEqual(1,services.Cart.Items.Count);Assert.IsTrue(Object.FindFirstObjectByType<TravelShopPage>().gameObject.activeInHierarchy);
            string lineId=services.Cart.Items[0].id;
            Assert.AreEqual(nav.CurrentSeatBooking.FarePerTraveler*2*100L,services.Cart.TotalCents);
            Invoke(nav,"ShowSeatSelection");seats.SelectSegment(0);Click(seats.transform,"Seat 2A");Click(seats.transform,"Confirm Seat");yield return null;
            Assert.AreEqual(1,services.Cart.Items.Count);Assert.AreEqual(lineId,services.Cart.Items[0].id);StringAssert.Contains("2A",services.Cart.Items[0].details);
            if(round)
            {
                var shop=Object.FindFirstObjectByType<TravelShopPage>();PointerClick(Find(shop.transform,"Add return flight"));yield return null;
                Select(Field<FlightResultsPage>(nav,"returnResults"),"UA-107");var returning=Field<SeatSelectionPage>(nav,"returnSeats");
                AssignSeats(returning);Click(returning.transform,"Confirm Seat");yield return null;
                Assert.AreEqual(2,services.Cart.Items.Count);Assert.IsFalse(shop.GetComponentsInChildren<UIButton>().Any(b=>b.name=="Add return flight"));
                Assert.AreEqual((nav.CurrentSeatBooking.FarePerTraveler+nav.CurrentReturnSeatBooking.FarePerTraveler)*2*100L,services.Cart.TotalCents);
                long total=services.Cart.TotalCents;Assert.IsTrue(services.Cart.Checkout(services.Cart.Quote,true).success);
                var reloaded=new AppServices(services.Catalog,store);reloaded.Accounts.Login("confirmed","test-pass");
                Assert.AreEqual(2,reloaded.Cart.History[0].items.Count);Assert.AreEqual(total,reloaded.Cart.History[0].TotalCents);
            }
            foreach(var item in services.Cart.Items.ToArray())services.Cart.Remove(item.id);
        }
    }
    [UnityTest] public IEnumerator SettingsPersistDefaultsWithoutChangingAnUnpaidCart()
    {
        var product=services.Catalog.products.First(p=>p.productType==ProductType.Restaurant&&p.endDate.year==2035);
        nav.OpenProduct(product);Click(Object.FindFirstObjectByType<TravelShopPage>().transform,"Add product to cart");long total=services.Cart.TotalCents;
        nav.OpenSettings();yield return null;var settings=Object.FindFirstObjectByType<TravelSettingsPage>();
        PointerClick(Find(settings.transform,"More default travelers"));PointerClick(Find(settings.transform,"Default cabin Business"));
        Assert.AreEqual(2,TravelPreferences.Travelers);Assert.AreEqual("Business",TravelPreferences.Cabin);yield return Capture("streamlined-settings");
        yield return SceneManager.LoadSceneAsync("DesktopLayout");yield return null;yield return null;
        nav=Object.FindFirstObjectByType<SidebarNavigation>();var flights=Field<FlightResultsPage>(nav,"flightResults");
        Assert.AreEqual(2,flights.PassengerCount);Assert.AreEqual("Business",flights.CabinClass);Assert.AreEqual(total,services.Cart.TotalCents);
        nav.OpenSettings();yield return null;settings=Object.FindFirstObjectByType<TravelSettingsPage>();PointerClick(Find(settings.transform,"Reset travel preferences"));
        Assert.AreEqual(1,TravelPreferences.Travelers);Assert.AreEqual("Economy",TravelPreferences.Cabin);
    }
    [UnityTearDown] public IEnumerator Cleanup()
    {
        if(original!=null)typeof(TravelAppRuntime).GetProperty("Services").SetValue(TravelAppRuntime.Instance,original);
        if(hadTravelers)PlayerPrefs.SetInt(TravelPreferences.TravelersKey,previousTravelers);else PlayerPrefs.DeleteKey(TravelPreferences.TravelersKey);
        if(hadCabin)PlayerPrefs.SetString(TravelPreferences.CabinKey,previousCabin);else PlayerPrefs.DeleteKey(TravelPreferences.CabinKey);
        PlayerPrefs.Save();yield return null;
    }
}
