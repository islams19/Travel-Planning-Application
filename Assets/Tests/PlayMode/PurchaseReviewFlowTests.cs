using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using TravelApp;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UIButton=UnityEngine.UI.Button;
using Object=UnityEngine.Object;

public sealed class PurchaseReviewFlowTests
{
    sealed class MemoryStore:ISaveStore
    {
        public string json;public bool fail;
        public SaveData Load()=>json==null?new SaveData():JsonUtility.FromJson<SaveData>(json);
        public void Save(SaveData data){if(fail)throw new IOException();json=JsonUtility.ToJson(data);}
    }
    AppServices original,services;MemoryStore store;SidebarNavigation nav;
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static T Field<T>(object o,string n)=>(T)o.GetType().GetField(n,Private).GetValue(o);
    static UIButton Find(Transform root,string name)=>root.GetComponentsInChildren<UIButton>().First(b=>b.name==name);
    static TMP_Text Text(Transform root,string name)=>root.GetComponentsInChildren<TMP_Text>().First(t=>t.name==name);
    static void Click(Transform root,string name)=>Find(root,name).onClick.Invoke();
    static void Pointer(UIButton button)
    {
        Assert.IsTrue(button.interactable,button.name);Canvas.ForceUpdateCanvases();var rect=(RectTransform)button.transform;
        var p=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center))};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(p,hits);Assert.IsNotEmpty(hits);
        Assert.AreEqual(button.gameObject,ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject),button.name+" must be reachable");
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,p,ExecuteEvents.pointerClickHandler);
    }
    IEnumerator Capture(string name)
    {
        var dir=Environment.GetEnvironmentVariable("TRAVEL_PREVIEW_DIR");if(string.IsNullOrEmpty(dir))yield break;
        yield return new WaitForSecondsRealtime(1);ScreenCapture.CaptureScreenshot(Path.Combine(dir,name+".png"));yield return null;yield return null;
    }
    [UnitySetUp] public IEnumerator Setup()
    {
        yield return null;var runtime=TravelAppRuntime.Instance;original=runtime.Services;store=new MemoryStore();
        services=new AppServices(Resources.Load<TravelCatalog>("TravelCatalog"),store);typeof(TravelAppRuntime).GetProperty("Services").SetValue(runtime,services);
        Assert.IsTrue(services.Accounts.Register("reviewflow","reviewflow@example.com","test-pass").success);
        yield return SceneManager.LoadSceneAsync("DesktopLayout");yield return null;yield return null;nav=Object.FindFirstObjectByType<SidebarNavigation>();
    }
    void AddProducts()
    {
        string start=DateTime.Today.AddDays(10).ToString("yyyy-MM-dd"),end=DateTime.Today.AddDays(12).ToString("yyyy-MM-dd");
        foreach(var type in new[]{ProductType.Hotel,ProductType.Restaurant,ProductType.Experience})
        {
            var p=services.Catalog.products.First(p=>p.productType==type&&p.endDate.year==2035);
            Assert.IsTrue(services.Cart.AddProduct(p.id,start,type==ProductType.Hotel?end:start,2,p.bookingOptions.Last().name,p.startTimes.LastOrDefault()).success);
        }
    }
    void AddFlight()
    {
        nav.StartNewTrip();nav.SearchExploreDestination("CUN");var day=DateTime.Today.AddDays(10);
        typeof(DateSelectionPage).GetMethod("RestoreDates",Private).Invoke(Field<DateSelectionPage>(nav,"datePage"),new object[]{(DateTime?)day,(DateTime?)null,true});
        var flights=Field<FlightResultsPage>(nav,"flightResults");typeof(FlightResultsPage).GetMethod("SetBookingOptions",Private).Invoke(flights,new object[]{1,"Economy"});
        typeof(SidebarNavigation).GetMethod("ShowFlightResults",Private).Invoke(nav,new object[]{day,(DateTime?)null});
        var flight=Field<List<FlightResultsPage.Flight>>(flights,"flights").Single(f=>f.Id=="B6-110");
        Click((Transform)flight.GetType().GetProperty("CardView",Private).GetValue(flight),"Select");
        var seats=Field<SeatSelectionPage>(nav,"seatPage");
        for(int i=0;i<seats.CurrentBooking.Flight.Segments.Count;i++)
        {
            seats.SelectSegment(i);Click(seats.transform,seats.GetComponentsInChildren<UIButton>().First(b=>b.name.StartsWith("Seat ")&&b.interactable).name);
        }
        Click(seats.transform,"Confirm Seat");Assert.AreEqual(4,services.Cart.Items.Count);
    }
    [UnityTest,Timeout(60000)] public IEnumerator MixedReceiptAndReviewFormSupportRealClicksEditingAndReload()
    {
        AddProducts();AddFlight();nav.OpenCart();yield return null;var shop=Object.FindFirstObjectByType<TravelShopPage>();
        var confirm=Find(shop.transform,"Review shared payment");Assert.AreEqual("Confirm Purchase",confirm.GetComponentInChildren<TMP_Text>().text);
        long total=services.Cart.TotalCents;Pointer(confirm);yield return null;Pointer(Find(shop.transform,"Approve simulated payment"));yield return null;
        var receipt=services.Cart.History[0];Assert.AreEqual(total,receipt.TotalCents);
        var view=Object.FindFirstObjectByType<JourneyReceiptView>();Assert.IsNotNull(view);
        Assert.AreEqual("$"+(total/100m).ToString("N2",CultureInfo.InvariantCulture)+" USD",Text(view.transform,"Receipt total").text);
        Assert.AreEqual("PAID",Text(view.transform,"Paid status").text);
        foreach(var item in receipt.items)
        {
            var card=view.transform.GetComponentsInChildren<RectTransform>().Single(t=>t.name=="Receipt item "+item.id);
            Assert.AreEqual(item.title,Text(card,"Receipt item title").text);
            Assert.AreEqual("$"+(item.TotalCents/100m).ToString("N2",CultureInfo.InvariantCulture),Text(card,"Receipt item amount").text);
            if(!string.IsNullOrEmpty(item.optionName))StringAssert.Contains(item.optionName,Text(card,"Receipt item choice").text);
            if(!string.IsNullOrEmpty(item.timeSlot))StringAssert.Contains(item.timeSlot,Text(card,"Receipt item choice").text);
        }
        yield return Capture("purchase-receipt");
        string first=receipt.items[0].id;Pointer(Find(view.transform,"Review purchase "+first));yield return null;
        var form=Object.FindFirstObjectByType<PurchaseReviewPage>();var submit=Find(form.transform,"Submit purchase review");Assert.IsFalse(submit.interactable);
        Pointer(Find(form.transform,"Review rating 5"));Assert.IsFalse(submit.interactable);
        var input=form.GetComponentInChildren<TMP_InputField>();Assert.AreEqual(1000,input.characterLimit);Assert.AreEqual(TMP_InputField.LineType.MultiLineNewline,input.lineType);
        input.text="The room was comfortable and the staff were friendly. Easy booking and a lovely place to stay.";yield return null;
        Assert.IsTrue(submit.interactable);yield return Capture("purchase-review-form");
        store.fail=true;Pointer(submit);yield return null;Assert.IsNotNull(Object.FindFirstObjectByType<PurchaseReviewPage>());
        StringAssert.Contains("Could not save",Text(form.transform,"Review validation").text);Assert.IsNull(services.Reviews.Find(receipt.id,first));
        store.fail=false;Pointer(submit);yield return null;
        view=Object.FindFirstObjectByType<JourneyReceiptView>();Assert.AreEqual(5,services.Reviews.Find(receipt.id,first).rating);
        Assert.AreEqual("Your review · 5 / 5",Text(view.transform,"Your purchase rating").text);yield return Capture("purchase-receipt-reviewed");
        Pointer(Find(view.transform,"Review purchase "+first));yield return null;form=Object.FindFirstObjectByType<PurchaseReviewPage>();
        Assert.AreEqual("Update review",Find(form.transform,"Submit purchase review").GetComponentInChildren<TMP_Text>().text);
        StringAssert.Contains("comfortable",form.GetComponentInChildren<TMP_InputField>().text);
        Pointer(Find(form.transform,"Review rating 4"));form.GetComponentInChildren<TMP_InputField>().text="A comfortable stay. Breakfast could have more options.";
        Pointer(Find(form.transform,"Submit purchase review"));yield return null;Assert.AreEqual(1,services.Reviews.ForReceipt(receipt.id).Count);
        Assert.AreEqual(4,services.Reviews.Find(receipt.id,first).rating);Assert.AreEqual(total,services.Cart.History[0].TotalCents);
        // The last line is a connecting flight. Reach its controls through the receipt scroll.
        view=Object.FindFirstObjectByType<JourneyReceiptView>();var scroll=view.GetComponentInChildren<ScrollRect>();scroll.verticalNormalizedPosition=0;yield return null;
        string flightId=receipt.items.Single(i=>i.type==ProductType.Flight).id;
        Pointer(Find(view.transform,"Receipt details "+flightId));yield return null;
        StringAssert.Contains("Seat",Text(view.transform,"Receipt booking details").text);Assert.IsFalse(Text(view.transform,"Receipt booking details").text.Contains("<b>"));
        scroll.verticalNormalizedPosition=0;yield return null;yield return Capture("purchase-flight-details");
        // Restore a fresh service and scene to exercise account-persisted reviews.
        services=new AppServices(services.Catalog,store);services.Accounts.Login("reviewflow","test-pass");
        typeof(TravelAppRuntime).GetProperty("Services").SetValue(TravelAppRuntime.Instance,services);
        yield return SceneManager.LoadSceneAsync("DesktopLayout");yield return null;yield return null;nav=Object.FindFirstObjectByType<SidebarNavigation>();nav.OpenCart();yield return null;
        shop=Object.FindFirstObjectByType<TravelShopPage>();Pointer(Find(shop.transform,"Open receipts"));yield return null;
        Assert.AreEqual("Receipt & reviews",Find(shop.transform,"View "+receipt.id).GetComponentInChildren<TMP_Text>().text);
        Pointer(Find(shop.transform,"View "+receipt.id));yield return null;
        view=Object.FindFirstObjectByType<JourneyReceiptView>();Assert.AreEqual("Your review · 4 / 5",Text(view.transform,"Your purchase rating").text);
    }
    [UnityTearDown] public IEnumerator Cleanup()
    {
        if(original!=null)typeof(TravelAppRuntime).GetProperty("Services").SetValue(TravelAppRuntime.Instance,original);yield return null;
    }
}
