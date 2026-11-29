using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using TravelApp;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static CatalogUi;
using UIButton=UnityEngine.UI.Button;

// The flight search layout reused for authored stays, dining and activities.
public sealed class ProductSearchPage : MonoBehaviour
{
    DateSelectionPage style,calendar;
    AppServices services;Action<Product,ProductSearchCriteria> choose;
    readonly Dictionary<ProductType,ProductSearchCriteria> states=new Dictionary<ProductType,ProductSearchCriteria>();
    ProductSearchCriteria criteria;
    readonly List<Action> choiceLabels=new List<Action>();
    RectTransform layout,results,filterMenu;
    TMP_InputField query;
    TMP_Text count,message;
    UIButton start,end,party,sort,filters,categoryButton;
    GameObject popup;
    public ProductSearchCriteria Criteria => criteria;
    public IReadOnlyList<Product> Results { get; private set; } = Array.Empty<Product>();
    public void Build(DateSelectionPage theme,AppServices app,Action<Product,ProductSearchCriteria> selected)
    {style=theme;services=app;choose=selected;}
    public void Show(ProductType type)
    {
        ClosePopup();choiceLabels.Clear();
        if(!states.TryGetValue(type,out criteria)){criteria=new ProductSearchCriteria{Type=type};states.Add(type,criteria);}
        if(layout!=null){layout.gameObject.SetActive(false);Destroy(layout.gameObject);}
        layout=Rect("Catalog layout",transform,0,0,0,0);layout.anchorMin=Vector2.zero;layout.anchorMax=Vector2.one;layout.offsetMin=layout.offsetMax=Vector2.zero;
        var surface=style.Panel("Product search",layout,40,104,1456,200);
        party=style.Control("Catalog quantity",surface,20,20,210,40,"",Pale,Blue,19,2);
        party.onClick.AddListener(()=>{criteria.Quantity=criteria.Quantity%6+1;Refresh();});DropdownChevron.Attach(party);
        categoryButton=style.Control("Catalog category",surface,250,20,300,40,"",Pale,Blue,19,2);
        Cycle(categoryButton,CategoryCaption(),Values(p=>p.categoryLabel),()=>criteria.Category,v=>criteria.Category=v);
        style.Control("Reset catalog search",surface,1210,20,220,40,"Reset search",Pale,Blue,19,2).onClick.AddListener(()=>{states.Remove(type);Show(type);});
        Label("Where label",surface,20,76,490,22,type==ProductType.Hotel?"Where to stay":type==ProductType.Restaurant?"Where to eat":"Where to explore",16,true,Muted);
        query=Input(style,"Catalog search",surface,20,100,490,64,"Search name or destination",criteria.Text);
        query.onEndEdit.AddListener(v=>criteria.Text=v);
        query.onSubmit.AddListener(v=>{criteria.Text=v;Refresh();});
        bool stay=type==ProductType.Hotel;
        Label("Start date label",surface,534,76,230,22,stay?"Check-in":"Visit date",16,true,Muted);
        start=style.Control("Catalog start date",surface,534,100,stay?210:440,64,"",Pale,Ink,20,2);
        start.onClick.AddListener(()=>OpenDates(false));
        if(stay)
        {
            Label("End date label",surface,764,76,210,22,"Check-out",16,true,Muted);
            end=style.Control("Catalog end date",surface,764,100,210,64,"",Pale,Ink,20,2);end.onClick.AddListener(()=>OpenDates(true));
        }
        else end=null;
        style.Control("Search products",surface,998,100,432,64,"Search "+Plural(),Blue,Color.white,23,1.4f).onClick.AddListener(()=>{criteria.Text=query.text;Refresh();});
        message=Label("Catalog validation",surface,20,174,1400,22,"",16,false,new Color32(168,49,54,255));
        count=Label("Catalog result count",layout,60,334,720,42,"",25,true);
        filters=style.Control("Catalog filters",layout,1058,330,150,50,"Filters",Pale,Blue,19,1.6f);
        sort=style.Control("Catalog sort",layout,1220,330,256,50,"",Pale,Blue,19,1.6f);
        DropdownChevron.Attach(sort);sort.onClick.AddListener(()=>{criteria.Sort=(criteria.Sort+1)%(type==ProductType.Experience?4:3);Refresh();});
        results=Scroll(layout,60,394,1436,470);
        var viewport=(RectTransform)results.parent;viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;viewport.offsetMin=new Vector2(60,30);viewport.offsetMax=new Vector2(-40,-394);
        BuildFilters();Refresh();
    }
    string Plural()=>criteria.Type==ProductType.Hotel?"stays":criteria.Type==ProductType.Restaurant?"restaurants":"activities";
    string CategoryCaption()=>criteria.Type==ProductType.Hotel?"Property type":criteria.Type==ProductType.Restaurant?"Cuisine":"Activity type";
    string[] Values(Func<Product,string> select)=>new[]{""}.Concat(services.Catalog.products.Where(p=>p!=null&&p.productType==criteria.Type).Select(select).Where(v=>!string.IsNullOrWhiteSpace(v)).Distinct().OrderBy(v=>v)).ToArray();
    void Cycle(UIButton button,string caption,string[] values,Func<string> current,Action<string> update)
    {
        void LabelChoice()=>button.GetComponentInChildren<TMP_Text>().text=caption+": "+(string.IsNullOrEmpty(current())?"Any":current());
        DropdownChevron.Attach(button);LabelChoice();choiceLabels.Add(LabelChoice);
        button.onClick.AddListener(()=>{update(values[(Array.IndexOf(values,current())+1)%values.Length]);LabelChoice();Refresh();});
    }
    void BuildFilters()
    {
        filterMenu=style.Panel("Product filters",layout,936,246,540,600);filterMenu.GetComponent<Image>().raycastTarget=true;
        Label("Filter title",filterMenu,20,14,500,38,"Filter "+Plural(),24,true);
        var price=Label("Maximum product price",filterMenu,20,70,500,32,"",19);
        float ceiling=Mathf.Max(100,Mathf.Ceil(services.Catalog.products.Where(p=>p!=null&&p.productType==criteria.Type).Select(p=>p.price).DefaultIfEmpty(100).Max()/50)*50);
        var track=style.Shape("Product price slider",filterMenu,32,110,476,28,Pale,3);track.GetComponent<Image>().raycastTarget=true;
        var handle=style.Shape("Handle",track,0,0,24,28,Blue,3);handle.anchorMin=handle.anchorMax=handle.pivot=new Vector2(0,.5f);handle.anchoredPosition=Vector2.zero;
        var slider=track.gameObject.AddComponent<Slider>();slider.handleRect=handle;slider.targetGraphic=handle.GetComponent<Image>();slider.minValue=0;slider.maxValue=ceiling;slider.wholeNumbers=true;
        slider.SetValueWithoutNotify(criteria.MaximumPrice<=0?ceiling:criteria.MaximumPrice);
        void PriceLabel()=>price.text=criteria.MaximumPrice<=0?"Maximum base price: Any":"Maximum base price: $"+criteria.MaximumPrice.ToString("0",CultureInfo.InvariantCulture);
        slider.onValueChanged.AddListener(v=>{criteria.MaximumPrice=v>=ceiling?0:Mathf.Max(1,v);PriceLabel();Refresh();});PriceLabel();
        UIButton Choice(string name,float y)=>style.Control("Filter "+name,filterMenu,20,y,500,44,"",Pale,Blue,19,2);
        var rating=Choice("Rating",160);var ratings=new[]{0f,3f,4f,4.5f};
        void RatingLabel()=>rating.GetComponentInChildren<TMP_Text>().text=criteria.MinimumRating==0?"Rating: Any":"Rating: "+criteria.MinimumRating.ToString("0.#",CultureInfo.InvariantCulture)+"+";
        rating.onClick.AddListener(()=>{criteria.MinimumRating=ratings[(Array.IndexOf(ratings,criteria.MinimumRating)+1)%ratings.Length];RatingLabel();Refresh();});RatingLabel();
        Cycle(Choice(CategoryCaption(),214),CategoryCaption(),Values(p=>p.categoryLabel),()=>criteria.Category,v=>criteria.Category=v);
        var features=new[]{""}.Concat(services.Catalog.products.Where(p=>p!=null&&p.productType==criteria.Type).SelectMany(p=>p.features??Array.Empty<string>()).Where(v=>!string.IsNullOrWhiteSpace(v)).Distinct().OrderBy(v=>v)).ToArray();
        string featureName=criteria.Type==ProductType.Hotel?"Amenity":criteria.Type==ProductType.Restaurant?"Dining preference":"Included features";
        Cycle(Choice(featureName,268),featureName,features,()=>criteria.Feature,v=>criteria.Feature=v);
        if(criteria.Type==ProductType.Restaurant)Cycle(Choice("Meal",322),"Meal",Values(p=>p.mealType),()=>criteria.Meal,v=>criteria.Meal=v);
        if(criteria.Type==ProductType.Experience)
        {
            Cycle(Choice("Difficulty",322),"Difficulty",Values(p=>p.difficulty),()=>criteria.Difficulty,v=>criteria.Difficulty=v);
            var duration=Choice("Duration",376);var minutes=new[]{0,60,120,180,240};
            void DurationLabel()=>duration.GetComponentInChildren<TMP_Text>().text=criteria.MaximumMinutes==0?"Duration: Any":"Duration: Up to "+criteria.MaximumMinutes+" min";
            duration.onClick.AddListener(()=>{criteria.MaximumMinutes=minutes[(Array.IndexOf(minutes,criteria.MaximumMinutes)+1)%minutes.Length];DurationLabel();Refresh();});DurationLabel();
        }
        Label("Price basis",filterMenu,20,438,500,52,"Price filters use the base price shown on each listing. Booking options may cost extra.",17,false,Muted).textWrappingMode=TextWrappingModes.Normal;
        style.Control("Clear product filters",filterMenu,20,520,238,48,"Clear filters",Pale,Blue,20).onClick.AddListener(()=>{criteria.ResetFilters();Show(criteria.Type);});
        style.Control("Done product filters",filterMenu,274,520,246,48,"Done",Blue,Color.white,20).onClick.AddListener(ClosePopup);
        filterMenu.parent.gameObject.SetActive(false);DropdownChevron.Attach(filters);
        filters.onClick.AddListener(()=>{bool open=popup!=filterMenu.parent.gameObject;ClosePopup();if(open){popup=filterMenu.parent.gameObject;popup.transform.SetAsLastSibling();popup.SetActive(true);}});
    }
    public void Refresh()
    {
        if(criteria==null||results==null)return;
        foreach(var label in choiceLabels)label();
        categoryButton.GetComponentInChildren<TMP_Text>().text=CategoryCaption()+": "+(criteria.Category.Length==0?"Any":criteria.Category);
        party.GetComponentInChildren<TMP_Text>().text=criteria.Quantity+" "+(criteria.Type==ProductType.Hotel?(criteria.Quantity==1?"room":"rooms"):criteria.Type==ProductType.Restaurant?(criteria.Quantity==1?"guest":"guests"):(criteria.Quantity==1?"participant":"participants"));
        start.GetComponentInChildren<TMP_Text>().text=criteria.Start?.ToString("ddd, MMM d",CultureInfo.InvariantCulture)??(criteria.Type==ProductType.Hotel?"Check-in date":"Visit date");
        if(end!=null)end.GetComponentInChildren<TMP_Text>().text=criteria.End?.ToString("ddd, MMM d",CultureInfo.InvariantCulture)??"Check-out date";
        string[] sorts={"Lowest price","Top rated","Name","Shortest"};sort.GetComponentInChildren<TMP_Text>().text="Sort: "+sorts[criteria.Sort];
        foreach(Transform child in results){child.gameObject.SetActive(false);Destroy(child.gameObject);}
        Results=criteria.Find(services.Catalog.products);count.text=Results.Count+" "+Plural()+" found";
        message.text="";
        if(Results.Count==0)Label("Empty catalog",results,24,24,1320,80,"No matches. Try different dates or clear a filter.",24,false,Muted).textWrappingMode=TextWrappingModes.Normal;
        for(int i=0;i<Results.Count;i++)BuildCard(Results[i],i);
        results.sizeDelta=new Vector2(-20,Math.Max(470,Results.Count*200));
    }
    void BuildCard(Product p,int row)
    {
        var card=style.Shape("Product "+p.id,results,0,row*200,1416,180,Color.white,1.6f);card.gameObject.AddComponent<Mask>().showMaskGraphic=true;
        var accent=style.Shape("Product image",card,0,0,180,180,new Color32(18,27,46,255),1.6f);
        if(p.productImage!=null){var img=accent.GetComponent<Image>();img.sprite=p.productImage;img.type=Image.Type.Simple;img.preserveAspect=true;img.color=Color.white;}
        else {Label("Category badge",accent,18,60,144,50,p.productType==ProductType.Hotel?"STAY":p.productType==ProductType.Restaurant?"DINE":"EXPLORE",22,true,Color.white).alignment=TextAlignmentOptions.Center;}
        Label("Product name",card,200,18,680,36,p.productName,25,true);
        Label("Product location",card,200,62,600,30,p.location,20,false,Muted);
        Label("Product features",card,200,102,700,28,string.Join(" · ",(p.features??Array.Empty<string>()).Take(3)),17,false,Muted);
        Label("Product category",card,200,140,700,26,p.categoryLabel+(string.IsNullOrEmpty(p.mealType)?"":" · "+p.mealType)+(string.IsNullOrEmpty(p.difficulty)?"":" · "+p.difficulty),18,false,Blue);
        Label("Product rating",card,920,22,190,32,p.rating.ToString("0.0",CultureInfo.InvariantCulture)+" / 5",23,true);
        Label("Product duration",card,920,66,190,30,p.durationMinutes>0?p.durationMinutes+" min":"Room options",18,false,Muted);
        long units=criteria.Type==ProductType.Hotel&&criteria.Start.HasValue&&criteria.End.HasValue&&p.priceUnit==ProductPriceUnit.Night?(criteria.End.Value-criteria.Start.Value).Days:1;
        var price=Label("Product price",card,1138,20,246,42,"$"+p.price.ToString("0.00",CultureInfo.InvariantCulture),30,true);price.alignment=TextAlignmentOptions.Right;
        Label("Product unit",card,1138,65,246,26,"from / "+(p.priceUnit==ProductPriceUnit.Night?"room-night":p.priceUnit==ProductPriceUnit.Person?"person":"booking"),16,false,Muted).alignment=TextAlignmentOptions.Right;
        Label("Product estimate",card,1110,96,274,24,"From $"+(p.price*criteria.Quantity*units).ToString("0.00",CultureInfo.InvariantCulture)+" total",16,false,Muted).alignment=TextAlignmentOptions.Right;
        style.Control("Choose "+p.id,card,1200,132,184,40,"Select",Blue,Color.white,20,1.8f).onClick.AddListener(()=>{ClosePopup();choose(p,criteria);});
    }
    void OpenDates(bool returning)
    {
        ClosePopup();
        if(calendar==null)
        {
            var root=Rect("Product dates",transform,0,0,0,0);root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
            calendar=root.gameObject.AddComponent<DateSelectionPage>();calendar.Build();var bg=root.GetComponent<Image>();bg.color=new Color(.04f,.08f,.15f,.38f);bg.raycastTarget=true;
            style.Control("Close product dates",root,968,778,176,56,"Close",Pale,Blue,20,2).onClick.AddListener(()=>calendar.gameObject.SetActive(false));
            root.gameObject.AddComponent<KeyboardFocusScope>();
            calendar.DatesConfirmed+=(a,b)=>{criteria.Start=a;criteria.End=criteria.Type==ProductType.Hotel?b:a;calendar.gameObject.SetActive(false);Refresh();};
        }
        transform.SetAsLastSibling();calendar.gameObject.SetActive(true);calendar.transform.SetAsLastSibling();
        calendar.RestoreDates(criteria.Start,criteria.End,criteria.Type!=ProductType.Hotel);calendar.ConfigureProductDates(criteria.Type==ProductType.Hotel);
        calendar.SetDestination(criteria.Type==ProductType.Hotel?"Stay dates":criteria.Type==ProductType.Restaurant?"Restaurant reservation":"Activity date");calendar.BeginDateEdit(returning);
    }
    void ClosePopup(){if(popup!=null)popup.SetActive(false);popup=null;}
    void OnDisable(){ClosePopup();if(calendar!=null)calendar.gameObject.SetActive(false);}
    void LateUpdate()
    {
        if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame){ClosePopup();if(calendar!=null)calendar.gameObject.SetActive(false);}
        if(popup==null||Mouse.current==null||!Mouse.current.leftButton.wasPressedThisFrame)return;
        var canvas=GetComponentInParent<Canvas>();var cam=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        var point=Mouse.current.position.ReadValue();if(!RectTransformUtility.RectangleContainsScreenPoint((RectTransform)popup.transform,point,cam)&&!RectTransformUtility.RectangleContainsScreenPoint((RectTransform)filters.transform,point,cam))ClosePopup();
    }
}
