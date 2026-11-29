using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using TravelApp;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UIButton=UnityEngine.UI.Button;
using Object=UnityEngine.Object;

public class SharedCartFlowTests
{
    class MemoryStore:ISaveStore { public SaveData Load()=>new SaveData();public void Save(SaveData d){} }
    AppServices original; AppServices services;
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static T Field<T>(object o,string name)=>(T)o.GetType().GetField(name,Private).GetValue(o);
    static void Click(Transform root,string name)
    {
        var b=root.GetComponentsInChildren<UIButton>(true).First(b=>b.name==name&&b.gameObject.activeInHierarchy);
        Assert.IsTrue(b.interactable,name);b.onClick.Invoke();
    }
    [UnityTest,Timeout(60000)] public IEnumerator FlightsProductsAndOnePaymentUseSharedCart()
    {
        yield return null;
        var runtime=TravelAppRuntime.Instance;original=runtime.Services;
        services=new AppServices(Resources.Load<TravelCatalog>("TravelCatalog"),new MemoryStore());
        typeof(TravelAppRuntime).GetProperty("Services").SetValue(runtime,services);
        Assert.IsTrue(services.Accounts.Register("carttest","cart@example.com","test-pass").success);
        yield return SceneManager.LoadSceneAsync("DesktopLayout");yield return null;yield return null;
        var nav=Object.FindFirstObjectByType<SidebarNavigation>();var search=GameObject.Find("searchflights_page").transform;
        Click(search,"card-Tokyo");var dates=Field<DateSelectionPage>(nav,"datePage");
        var day=DateTime.Today.AddDays(10);
        typeof(DateSelectionPage).GetMethod("RestoreDates",Private).Invoke(dates,new object[]{(DateTime?)day,(DateTime?)null,true});
        typeof(SidebarNavigation).GetMethod("ShowFlightResults",Private).Invoke(nav,new object[]{day,(DateTime?)null});
        var flights=Field<FlightResultsPage>(nav,"flightResults");
        Click(flights.transform.Find("Flight results scroll/Viewport/Flight cards/JetBlue"),"Select");
        var seats=Field<SeatSelectionPage>(nav,"seatPage");Click(seats.transform,"Seat 1A");Click(seats.transform,"Confirm Seat");
        Assert.AreEqual(1,services.Cart.Items.Count);Assert.AreEqual(ProductType.Flight,services.Cart.Items[0].type);
        StringAssert.Contains("1A",services.Cart.Items[0].details);
        typeof(SidebarNavigation).GetMethod("ShowSeatSelection",Private).Invoke(nav,null);
        Click(seats.transform,"Confirm Seat");
        Assert.AreEqual(1,services.Cart.Items.Count,"Repeated flight handoff must not duplicate the itinerary");
        var shop=Object.FindFirstObjectByType<TravelShopPage>();
        foreach(var type in new[]{ProductType.Hotel,ProductType.Restaurant,ProductType.Experience})
        {
            nav.OpenCategory(type);
            var product=services.Catalog.products.First(p=>p.productType==type && p.endDate.year==2035);
            Click(shop.transform,"Choose "+product.id);Click(shop.transform,"Add product to cart");
            yield return null;
        }
        Assert.AreEqual(4,services.Cart.Items.Count);long total=services.Cart.TotalCents;
        Canvas.ForceUpdateCanvases();
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.temporaryCachePath,"shared-cart-preview.png"));yield return null;
        Click(shop.transform,"Review shared payment");Click(shop.transform,"Decline simulated payment");
        Assert.AreEqual(4,services.Cart.Items.Count);Assert.AreEqual(0,services.Cart.History.Count);
        Click(shop.transform,"Approve simulated payment");Assert.AreEqual(0,services.Cart.Items.Count);
        Assert.AreEqual(1,services.Cart.History.Count);Assert.AreEqual(4,services.Cart.History[0].items.Count);Assert.AreEqual(total,services.Cart.History[0].TotalCents);
        Assert.IsTrue(shop.GetComponentsInChildren<TMP_Text>().Any(t=>t.name=="Simulation notice"&&t.text.Contains("No real money was charged")));
        Assert.IsNotNull(shop.GetComponentInChildren<JourneyReceiptView>());
        Assert.AreEqual(4,shop.GetComponentsInChildren<TMP_Text>().Count(t=>t.name=="Receipt item title"));
        Assert.IsFalse(shop.GetComponentInChildren<JourneyReceiptView>().GetComponentsInChildren<TMP_Text>().Any(t=>t.text.Contains("<b>")));
        Click(shop.transform,"Open receipts");Assert.IsTrue(shop.GetComponentsInChildren<UIButton>().Any(b=>b.name=="View "+services.Cart.History[0].id));
        nav.OpenCart();Click(shop.transform,"Open receipts");Click(shop.transform,"View "+services.Cart.History[0].id);
        Assert.IsTrue(shop.gameObject.activeInHierarchy);
    }
    [UnityTearDown] public IEnumerator Cleanup()
    {
        if(original!=null && TravelAppRuntime.Instance!=null)typeof(TravelAppRuntime).GetProperty("Services").SetValue(TravelAppRuntime.Instance,original);
        yield return null;
    }
}
