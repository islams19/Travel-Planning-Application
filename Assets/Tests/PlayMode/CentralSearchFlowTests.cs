using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using TravelApp;
using TravelApp.FlightMap;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UIButton=UnityEngine.UI.Button;
using Object=UnityEngine.Object;

public class CentralSearchFlowTests
{
    class MemoryStore:ISaveStore {public SaveData Load()=>new SaveData();public void Save(SaveData d){}}
    AppServices original,services;SidebarNavigation nav;
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static T Field<T>(object o,string name)=>(T)o.GetType().GetField(name,Private).GetValue(o);
    static UIButton Button(Transform root,string name)=>root.GetComponentsInChildren<UIButton>(true).First(b=>b.name==name&&b.gameObject.activeInHierarchy);
    static void Click(Transform root,string name){var b=Button(root,name);Assert.IsTrue(b.interactable,name);b.onClick.Invoke();}
    [UnitySetUp] public IEnumerator Setup()
    {
        yield return null;var runtime=TravelAppRuntime.Instance;original=runtime.Services;
        services=new AppServices(Resources.Load<TravelCatalog>("TravelCatalog"),new MemoryStore());
        typeof(TravelAppRuntime).GetProperty("Services").SetValue(runtime,services);
        yield return SceneManager.LoadSceneAsync("DesktopLayout");yield return null;yield return null;
        nav=Object.FindFirstObjectByType<SidebarNavigation>();
    }
    IEnumerator Capture(string name)
    {
        string path=Environment.GetEnvironmentVariable("TRAVEL_PREVIEW_DIR");
        if(!string.IsNullOrEmpty(path)){yield return new WaitForSecondsRealtime(1);Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(path,name+".png"));yield return null;yield return null;}
    }
    [UnityTest,Timeout(60000)] public IEnumerator RestaurantCanBeBoughtWithoutAFlightAndAllMoneyFlowsLiveUnderMyCart()
    {
        var buttons=Field<UIButton[]>(nav,"buttons");
        Assert.AreEqual("Search",buttons[0].GetComponentInChildren<TMP_Text>().text);Assert.AreEqual("My Cart",buttons[2].GetComponentInChildren<TMP_Text>().text);
        Assert.IsFalse(nav.GetComponentInParent<Canvas>().GetComponentsInChildren<UIButton>(true).Any(b=>b.name=="Stays and activities"||b.name=="Shared cart"));
        var search=GameObject.Find("searchflights_page");
        Assert.IsNotNull(search.transform.Find("Search categories/Search category Activities"));
        Assert.AreEqual(TextWrappingModes.NoWrap,Field<TMP_Text>(nav,"headerSubtitle").textWrappingMode);
        yield return Capture("central-search-flights");
        Click(search.transform,"Search category Restaurants");
        var shop=Object.FindFirstObjectByType<TravelShopPage>();
        Assert.IsTrue(shop.transform.Find("Search categories").gameObject.activeSelf);
        Assert.IsFalse(shop.transform.Find("My Cart sections").gameObject.activeSelf);
        yield return Capture("central-search-restaurants");
        var restaurant=services.Catalog.products.First(p=>p.productType==ProductType.Restaurant&&p.endDate.year==2035);
        Click(shop.transform,"Choose "+restaurant.id);Click(shop.transform,"Add product to cart");yield return null;
        Assert.AreEqual(1,services.Cart.Items.Count);Assert.IsNull(Field<FlightResultsPage>(nav,"flightResults").SelectedDeparture);
        Assert.IsTrue(shop.transform.Find("My Cart sections").gameObject.activeSelf);
        Assert.AreEqual(2,shop.transform.Find("My Cart sections").GetComponentsInChildren<UIButton>().Length);
        Assert.IsNull(shop.transform.Find("My Cart sections/Open saved plans"));
        Assert.AreEqual("Checkout",Button(shop.transform,"Open shared cart").GetComponentInChildren<TMP_Text>().text);
        Assert.AreEqual("My Trips",Button(shop.transform,"Open receipts").GetComponentInChildren<TMP_Text>().text);
        Click(shop.transform,"Open shared cart");yield return Capture("central-my-cart");
        Click(shop.transform,"Review shared payment");Click(shop.transform,"Approve simulated payment");Assert.IsEmpty(services.Cart.Items);Assert.AreEqual(1,services.Cart.History.Count);
        buttons[0].onClick.Invoke();buttons[2].onClick.Invoke();
        Click(shop.transform,"Open receipts");Click(shop.transform,"View "+services.Cart.History[0].id);
        Assert.IsTrue(shop.GetComponentsInChildren<TMP_Text>().Any(t=>t.name=="Receipt item title"&&t.text.Contains(restaurant.productName)));
    }
    [UnityTest,Timeout(60000)] public IEnumerator WorldMapUsesProductObjectsAndReturnsToUnchangedFlightView()
    {
        Field<UIButton[]>(nav,"buttons")[1].onClick.Invoke();yield return null;yield return null;
        var explorer=Object.FindFirstObjectByType<ProductMapExplorer>();var map=Object.FindFirstObjectByType<FlightMapViewport>();
        var selector=Object.FindFirstObjectByType<FlightLocationSelector>();var departure=selector.Departure.code;var destination=selector.Destination.code;var view=map.CaptureView();
        explorer.SelectMode(3);yield return null;yield return null;
        Assert.IsNotEmpty(explorer.VisibleProducts);Assert.IsTrue(explorer.VisibleProducts.All(p=>p.productType==ProductType.Restaurant));Assert.Greater(explorer.PinCount,0);
        Assert.IsTrue(explorer.VisibleProducts.All(p=>services.Catalog.products.Contains(p)));
        Canvas.ForceUpdateCanvases();
        var pin=explorer.GetComponentsInChildren<UIButton>().FirstOrDefault(b=>b.name.StartsWith("Product pin"));
        // Pins live in the existing map's coordinate system and must receive real pointer hits.
        Assert.IsNotNull(pin);var rect=(RectTransform)pin.transform;
        var point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);
        Assert.IsTrue(hits.Any(h=>h.gameObject==pin.gameObject||h.gameObject.transform.IsChildOf(pin.transform)),"Product pin should be clickable");
        pin.onClick.Invoke();yield return Capture("central-map-restaurants");
        var book=explorer.GetComponentsInChildren<UIButton>().First(b=>b.name.StartsWith("Map book"));var id=book.name.Substring("Map book ".Length);
        book.onClick.Invoke();var shop=Object.FindFirstObjectByType<TravelShopPage>();
        StringAssert.Contains(services.Product(id).productName,shop.GetComponentsInChildren<TMP_Text>().Single(t=>t.name=="Selected product").text);
        Click(shop.transform,"Add product to cart");Assert.AreEqual(1,services.Cart.Items.Count);Assert.AreEqual(id,services.Cart.Items[0].productId);
        Assert.IsNull(Field<FlightResultsPage>(nav,"flightResults").SelectedDeparture);
        Field<UIButton[]>(nav,"buttons")[1].onClick.Invoke();yield return null;
        explorer.SelectMode(0);yield return null;
        Assert.AreEqual(departure,selector.Departure.code);Assert.AreEqual(destination,selector.Destination.code);
        Assert.AreEqual(view.Zoom,map.Zoom,.001f);Assert.Less(Vector2.Distance(view.Position,map.ContentRect.anchoredPosition),.1f);
        foreach(int category in new[]{2,4}){explorer.SelectMode(category);yield return null;Assert.IsNotEmpty(explorer.VisibleProducts);}
    }
    [UnityTearDown] public IEnumerator Cleanup(){if(original!=null&&TravelAppRuntime.Instance!=null)typeof(TravelAppRuntime).GetProperty("Services").SetValue(TravelAppRuntime.Instance,original);yield return null;}
}
