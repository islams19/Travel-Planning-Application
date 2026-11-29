using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using TravelApp;
using TravelApp.FlightMap;
using UnityEngine;
using UnityEngine.UI;
using static DateSelectionPage;

// Adds product discovery to the existing offline map; flight selections and camera are preserved.
public sealed class ProductMapExplorer : MonoBehaviour
{
    static readonly Color Blue=new Color32(47,80,247,255), Pale=new Color32(235,240,255,255), Ink=new Color32(29,40,59,255), Muted=new Color32(96,113,139,255);
    DateSelectionPage style;TravelCatalog catalog;Action<Product> open;
    FlightMapViewport map;FlightPriceManager prices;FlightMapManager manager;AirplaneAnimationController animation;
    RectTransform productPanel, list, layer;TMP_Text count;
    readonly List<UnityEngine.UI.Button> modes=new List<UnityEngine.UI.Button>();
    readonly Dictionary<GameObject,bool> flightObjects=new Dictionary<GameObject,bool>();
    readonly List<RectTransform> pins=new List<RectTransform>();
    IReadOnlyList<Product> products=Array.Empty<Product>();
    List<Product> selectedGroup;
    FlightMapViewport.ViewState flightView;
    bool oldPrices,oldManager,oldAnimation;
    float lastZoom=-1;
    public int ModeCode { get; private set; }
    public IReadOnlyList<Product> VisibleProducts => products;
    public int PinCount => pins.Count;
    public void Build(DateSelectionPage theme,TravelCatalog data,Action<Product> openProduct)
    {
        style=theme;catalog=data;open=openProduct;
        map=GetComponentInChildren<FlightMapViewport>(true);prices=GetComponentInChildren<FlightPriceManager>(true);
        manager=GetComponentInChildren<FlightMapManager>(true);animation=GetComponentInChildren<AirplaneAnimationController>(true);
        var selector=GetComponentInChildren<FlightLocationSelector>(true);
        if(map==null || selector==null) {enabled=false;return;}
        // Reserve a toolbar above the whole map, rather than covering markers or flight controls.
        var root=selector.transform.parent as RectTransform;
        root.offsetMax=new Vector2(root.offsetMax.x,root.offsetMax.y-76);
        string[] labels={"Flights","All places","Stays","Restaurants","Activities"};
        for(int i=0;i<labels.Length;i++)
        {
            int choice=i;
            var button=style.Control("Map category "+labels[i],transform,40+i*234,10,218,52,labels[i],i==0?Blue:Pale,i==0?Color.white:Blue,20);
            button.onClick.AddListener(()=>SelectMode(choice));modes.Add(button);
        }
        var source=(RectTransform)selector.transform;
        productPanel=Rect("Product map panel",source.parent,0,0,360,700);
        productPanel.anchorMin=source.anchorMin;productPanel.anchorMax=source.anchorMax;productPanel.pivot=source.pivot;
        productPanel.sizeDelta=source.sizeDelta;productPanel.anchoredPosition=source.anchoredPosition;
        productPanel.gameObject.AddComponent<Image>().color=Color.white;
        Text("Map places title",productPanel,20,16,320,34,"Places to book",25,Ink,true,TextAlignmentOptions.Left);
        count=Text("Map places count",productPanel,20,54,320,52,"",17,Muted,false,TextAlignmentOptions.TopLeft);count.textWrappingMode=TextWrappingModes.Normal;
        style.Control("Show all map places",productPanel,20,112,320,42,"Show all in this category",Pale,Blue,17).onClick.AddListener(()=>{selectedGroup=null;DrawList();});
        var viewport=Rect("Product map list",productPanel,20,170,320,500);
        viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;viewport.offsetMin=new Vector2(20,20);viewport.offsetMax=new Vector2(-20,-170);
        viewport.gameObject.AddComponent<Image>().color=Color.white;viewport.gameObject.AddComponent<RectMask2D>();
        list=Rect("Product map list content",viewport,0,0,320,500);list.anchorMin=Vector2.up;list.anchorMax=Vector2.one;list.sizeDelta=new Vector2(0,500);
        var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=list;scroll.horizontal=false;scroll.scrollSensitivity=40;scroll.movementType=ScrollRect.MovementType.Clamped;
        var track=Rect("Places scrollbar",viewport,0,0,8,500);track.anchorMin=Vector2.right;track.anchorMax=Vector2.one;track.offsetMin=new Vector2(-8,0);track.offsetMax=Vector2.zero;
        track.gameObject.AddComponent<Image>().color=Pale;
        var handle=Rect("Handle",track,0,0,8,500);handle.anchorMin=Vector2.zero;handle.anchorMax=Vector2.one;handle.offsetMin=handle.offsetMax=Vector2.zero;
        var image=handle.gameObject.AddComponent<Image>();image.color=Muted;
        var bar=track.gameObject.AddComponent<Scrollbar>();bar.handleRect=handle;bar.targetGraphic=image;bar.direction=Scrollbar.Direction.BottomToTop;
        scroll.verticalScrollbar=bar;scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
        layer=Rect("Product map pins",map.ContentRect,0,0,0,0);layer.anchorMin=layer.anchorMax=layer.pivot=new Vector2(.5f,.5f);
        productPanel.gameObject.SetActive(false);layer.gameObject.SetActive(false);
    }
    public void SelectMode(int mode)
    {
        if(map==null || productPanel==null)return;
        mode=Mathf.Clamp(mode,0,4);
        bool wasFlight=ModeCode==0, flight=mode==0;
        if(wasFlight && !flight)
        {
            flightView=map.CaptureView();flightObjects.Clear();
            foreach(var t in GetComponentsInChildren<Transform>(true))
                if(t.name=="ControlsAndInformation" || t.name=="PriceMarkerLayer" || t.name=="Demo fare banner" ||
                    t.name=="GreatCircleRoute" || t.name=="Airplane" || t.name=="DepartureMarker" || t.name=="DestinationMarker" ||
                    t.name.StartsWith("CityLabel_") || t.name=="Text_Arrived at destination")
                    flightObjects[t.gameObject]=t.gameObject.activeSelf;
            oldPrices=prices!=null&&prices.enabled;oldManager=manager!=null&&manager.enabled;oldAnimation=animation!=null&&animation.enabled;
            if(prices!=null)prices.enabled=false;if(manager!=null)manager.enabled=false;if(animation!=null)animation.enabled=false;
            foreach(var o in flightObjects.Keys)o.SetActive(false);
        }
        ModeCode=mode;
        productPanel.gameObject.SetActive(!flight);layer.gameObject.SetActive(!flight);
        for(int i=0;i<modes.Count;i++){modes[i].targetGraphic.color=i==mode?Blue:Pale;modes[i].GetComponentInChildren<TMP_Text>().color=i==mode?Color.white:Blue;}
        if(flight)
        {
            if(!wasFlight)
            {
                foreach(var pair in flightObjects)if(pair.Key!=null)pair.Key.SetActive(pair.Value);
                if(prices!=null)prices.enabled=oldPrices;if(manager!=null)manager.enabled=oldManager;if(animation!=null)animation.enabled=oldAnimation;
                map.RestoreView(flightView);
            }
            return;
        }
        selectedGroup=null;RefreshProducts();map.ResetView();lastZoom=-1;
    }
    public void RefreshProducts()
    {
        if(ModeCode==0 || catalog==null)return;
        ProductType? type=ModeCode==2?ProductType.Hotel:ModeCode==3?ProductType.Restaurant:ModeCode==4?ProductType.Experience:(ProductType?)null;
        products=ProductMapCatalog.Find(catalog,type);selectedGroup=null;DrawList();BuildPins();
    }
    void OnEnable(){if(productPanel!=null && ModeCode!=0)RefreshProducts();}
    void DrawList()
    {
        foreach(Transform child in list){child.gameObject.SetActive(false);Destroy(child.gameObject);}
        var shown=selectedGroup??products.ToList();
        count.text=shown.Count+" offering(s) · "+(selectedGroup==null?"all map locations":"selected pin")+"\nApproximate demo locations";
        if(shown.Count==0)Text("No map places",list,4,8,300,90,"No mapped offerings in this category. Other products may still be found in Search.",18,Muted,false,TextAlignmentOptions.TopLeft).textWrappingMode=TextWrappingModes.Normal;
        for(int i=0;i<shown.Count;i++)
        {
            var p=shown[i];var card=style.Shape("Map product "+p.id,list,0,i*150,300,138,Pale,2);
            var title=Text("Map product name",card,12,8,276,48,p.productName,19,Ink,true,TextAlignmentOptions.TopLeft);title.textWrappingMode=TextWrappingModes.Normal;title.overflowMode=TextOverflowModes.Ellipsis;title.richText=false;
            var city=Text("Map product location",card,12,58,276,24,p.location,16,Muted,false,TextAlignmentOptions.Left);city.overflowMode=TextOverflowModes.Ellipsis;city.richText=false;
            var unit=p.priceUnit==ProductPriceUnit.Night?"night":p.priceUnit==ProductPriceUnit.Person?"person":"booking";
            style.Control("Map book "+p.id,card,12,92,276,36,"View · $"+p.price.ToString("0.00",CultureInfo.InvariantCulture)+" / "+unit,Blue,Color.white,17).onClick.AddListener(()=>open(p));
        }
        list.sizeDelta=new Vector2(0,Math.Max(500,shown.Count*150));
    }
    void BuildPins()
    {
        foreach(var pin in pins){pin.gameObject.SetActive(false);Destroy(pin.gameObject);}pins.Clear();
        // Cluster screen-nearby places; one clickable pin opens every offering in that cluster.
        var clusters=new List<List<Product>>();
        foreach(var p in products)
        {
            var point=map.CoordinateToLocal(p.latitude,p.longitude)*map.Zoom;
            var group=clusters.FirstOrDefault(g=>Vector2.Distance(map.CoordinateToLocal(g[0].latitude,g[0].longitude)*map.Zoom,point)<92);
            if(group==null){group=new List<Product>();clusters.Add(group);}group.Add(p);
        }
        foreach(var group in clusters)
        {
            var point=map.CoordinateToLocal(group[0].latitude,group[0].longitude);
            var button=style.Control("Product pin "+group[0].id,layer,0,0,96,48,group.Count+" place"+(group.Count==1?"":"s"),Blue,Color.white,17);
            var pin=(RectTransform)button.transform;pin.anchorMin=pin.anchorMax=pin.pivot=new Vector2(.5f,.5f);pin.anchoredPosition=point;
            pin.localScale=Vector3.one/Mathf.Max(.01f,map.Zoom);pins.Add(pin);
            button.onClick.AddListener(()=>{selectedGroup=group;DrawList();});
        }
        lastZoom=map.Zoom;
    }
    void LateUpdate()
    {
        if(ModeCode==0 || map==null || layer==null)return;
        if(!Mathf.Approximately(lastZoom,map.Zoom))BuildPins();
        layer.SetAsLastSibling();
    }
    static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {
        var rect=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;rect.gameObject.layer=parent.gameObject.layer;rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.up;rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);return rect;
    }
}
