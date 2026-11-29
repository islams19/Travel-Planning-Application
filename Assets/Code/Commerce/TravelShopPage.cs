using System;
using System.Globalization;
using System.Linq;
using TMPro;
using TravelApp;
using UnityEngine;
using UnityEngine.UI;
using static DateSelectionPage;

// Blue desktop presentation for the shared object catalog, cart and simulated checkout.
public sealed class TravelShopPage : MonoBehaviour
{
    static readonly Color Blue=new Color32(47,80,247,255), Ink=new Color32(29,40,59,255), Muted=new Color32(96,113,139,255), Pale=new Color32(235,240,255,255);
    DateSelectionPage style;
    AppServices services;
    RectTransform body, content;
    TMP_Text status;
    TMP_InputField start, end, quantity;
    ProductSearchPage catalogSearch;
    string flightFollowUpCaption;Action flightFollowUp;
    public event Action<string> ViewChanged;
    public event Action FlightSearchRequested;
    RectTransform searchTabs, cartTabs;
    ProductType category=ProductType.Hotel;
    string quote;
    public void Build(DateSelectionPage theme,AppServices app)
    {
        style=theme;services=app;
        var bg=gameObject.AddComponent<Image>();bg.color=new Color32(245,247,250,255);bg.raycastTarget=false;
        searchTabs=Rect("Search categories",transform,40,24,1416,52);
        BuildSearchTabs(theme,searchTabs,()=>FlightSearchRequested?.Invoke(),ShowCategory);
        cartTabs=Rect("My Cart sections",transform,40,24,1416,52);
        style.Control("Open shared cart",cartTabs,0,0,260,52,"Checkout",Blue,Color.white,21).onClick.AddListener(ShowCart);
        style.Control("Open receipts",cartTabs,276,0,260,52,"My Trips",Pale,Blue,21).onClick.AddListener(ShowReceipts);
        Label("Demo notice",cartTabs,568,0,840,52,"SIMULATION · No real charges",18,Muted);
        status=Label("Shop status",transform,40,90,1436,76,"",19,Ink); status.textWrappingMode=TextWrappingModes.Normal;
        body=Rect("Shop body",transform,40,178,1436,650);
        var catalogRoot=Rect("Product search page",transform,0,0,0,0);catalogRoot.anchorMin=Vector2.zero;catalogRoot.anchorMax=Vector2.one;catalogRoot.offsetMin=catalogRoot.offsetMax=Vector2.zero;
        catalogSearch=catalogRoot.gameObject.AddComponent<ProductSearchPage>();catalogSearch.Build(theme,app,(product,request)=>ShowProduct(product,request));catalogRoot.gameObject.SetActive(false);
    }
    static string Money(long cents)=>"$"+(cents/100m).ToString("N2",CultureInfo.InvariantCulture);
    static string Unit(ProductPriceUnit unit)=>unit==ProductPriceUnit.Night?"room / night":unit==ProductPriceUnit.Person?"person":"booking";
    void Clear()
    {
        if(catalogSearch!=null)catalogSearch.gameObject.SetActive(false);status.gameObject.SetActive(true);
        foreach(Transform child in body){child.gameObject.SetActive(false);Destroy(child.gameObject);}
        status.text=services.Accounts.IsLoggedIn?"Cart and receipts are saved to your account.":"Guest mode: cart and receipts last for this session. Sign in to keep purchases after restarting.";
    }
    public void SetStatus(string text) { status.text=text; }
    public static void BuildSearchTabs(DateSelectionPage theme,Transform parent,Action flights,Action<ProductType> category)
    {
        theme.Control("Search category Flights",parent,0,0,240,52,"Flights",Pale,Blue,21).onClick.AddListener(()=>flights());
        var types=new[]{ProductType.Hotel,ProductType.Restaurant,ProductType.Experience};
        var labels=new[]{"Stays","Restaurants","Activities"};
        for(int i=0;i<types.Length;i++)
        {
            var type=types[i];theme.Control("Search category "+labels[i],parent,260+i*260,0,240,52,labels[i],Pale,Blue,21).onClick.AddListener(()=>category(type));
        }
    }
    public void ShowCategory(ProductType type) { category=type;ShowCatalog(); }
    public void ShowCatalog()
    {
        Clear();Mode(0,"Search");status.gameObject.SetActive(false);
        catalogSearch.gameObject.SetActive(true);catalogSearch.Show(category);
        searchTabs.SetAsLastSibling();
    }
    public void ShowProduct(Product product) => ShowProduct(product,null);
    void ShowProduct(Product product,ProductSearchCriteria request)
    {
        category=product.productType;Clear();Mode(0,"Search");
        style.Control("Back to search",body,0,0,220,48,"Back to search",Pale,Blue,20).onClick.AddListener(ShowCatalog);
        Label("Selected product",body,0,70,1416,42,product.productName+" · "+product.location,29,Ink,true);
        var description=Label("Product description",body,0,124,1400,66,product.description,21,Muted);description.textWrappingMode=TextWrappingModes.Normal;
        Label("Booking basis",body,0,206,1416,36,"From "+Money((long)Math.Round((decimal)product.price*100m))+" / "+Unit(product.priceUnit)+" · Available "+product.startDate.ToDateTime().ToString("yyyy-MM-dd")+" to "+product.endDate.ToDateTime().ToString("yyyy-MM-dd"),20,Ink);
        var day=request?.Start??(product.startDate.ToDateTime()>DateTime.Today?product.startDate.ToDateTime():DateTime.Today);
        bool stay=category==ProductType.Hotel;
        Label("Start caption",body,0,262,420,30,stay?"Check-in (YYYY-MM-DD)":"Visit date (YYYY-MM-DD)",20,Ink);
        start=Input("Product start date",body,0,302,420,56,"YYYY-MM-DD",day.ToString("yyyy-MM-dd"));
        end=null;
        if(stay)
        {
            Label("End caption",body,460,262,420,30,"Check-out (YYYY-MM-DD)",20,Ink);
            end=Input("Product end date",body,460,302,420,56,"YYYY-MM-DD",(request?.End??day.AddDays(1)).ToString("yyyy-MM-dd"));
        }
        Label("Quantity caption",body,920,262,420,30,stay?"Rooms":category==ProductType.Restaurant?"Guests":"Participants",20,Ink);
        quantity=Input("Product quantity",body,920,302,240,56,"1–6",(request?.Quantity??1).ToString());quantity.contentType=TMP_InputField.ContentType.IntegerNumber;
        var options=product.bookingOptions??Array.Empty<ProductBookingOption>();int selectedOption=0;
        var times=product.startTimes??Array.Empty<string>();int selectedTime=0;
        Label("Option caption",body,0,388,680,30,stay?"Room choice":category==ProductType.Restaurant?"Seating choice":"Experience option",20,Ink);
        var option=style.Control("Product booking option",body,0,430,680,52,"",Pale,Blue,20);DropdownChevron.Attach(option);
        UnityEngine.UI.Button time=null;
        if(times.Length>0)
        {
            Label("Time caption",body,720,388,440,30,category==ProductType.Restaurant?"Reservation time (local)":"Start time (local)",20,Ink);
            time=style.Control("Product start time",body,720,430,440,52,"",Pale,Blue,20);DropdownChevron.Attach(time);
        }
        var preview=Label("Product total",body,0,544,1416,36,"",24,Ink,true);
        Action update=()=>
        {
            string name=options.Length>0?options[selectedOption].name:"";
            option.GetComponentInChildren<TMP_Text>().text=options.Length==0?"Standard booking":name+(options[selectedOption].surchargePerUnit>0?" (+$"+options[selectedOption].surchargePerUnit.ToString("0.00",CultureInfo.InvariantCulture)+" / "+Unit(product.priceUnit)+")":" (included)");
            option.interactable=options.Length>1;
            if(time!=null){time.GetComponentInChildren<TMP_Text>().text=times[selectedTime];time.interactable=times.Length>1;}
            int.TryParse(quantity.text,out var count);int units=1;
            if(product.priceUnit==ProductPriceUnit.Night&&ProductQuery.Date(start.text,out var a)&&end!=null&&ProductQuery.Date(end.text,out var b))units=(b-a).Days;
            preview.text=count>=1&&count<=6&&units>=1&&units<=365?"Item total: "+Money(ProductBookingChoices.UnitCents(product,name)*count*units):"Enter valid dates and quantity.";
        };
        option.onClick.AddListener(()=>{selectedOption=(selectedOption+1)%options.Length;update();});
        if(time!=null)time.onClick.AddListener(()=>{selectedTime=(selectedTime+1)%times.Length;update();});
        start.onValueChanged.AddListener(_=>update());if(end!=null)end.onValueChanged.AddListener(_=>update());quantity.onValueChanged.AddListener(_=>update());update();
        style.Control("Add product to cart",body,996,594,420,56,"Add to Cart",Blue,Color.white,23).onClick.AddListener(()=>
        {
            int.TryParse(quantity.text,out var count);
            var result=services.Cart.AddProduct(product.id,start.text.Trim(),end!=null?end.text.Trim():start.text.Trim(),count,options.Length>0?options[selectedOption].name:"",times.Length>0?times[selectedTime]:"");
            if(result.success)ShowCart();status.text=result.message;
        });
    }
    public void SetFlightFollowUp(string caption,Action action){flightFollowUpCaption=caption;flightFollowUp=action;}
    public void ShowCart()
    {
        var migrated=services.Cart.ImportConfirmedDrafts();
        Clear();Mode(1,"My Cart");quote=services.Cart.Quote;
        if(!migrated.success)status.text=migrated.message;
        var items=services.Cart.Items;
        Label("Cart heading",body,0,0,800,40,"Confirmed & unpaid · "+items.Count+" item(s)",28,Ink,true);
        Label("Cart total",body,860,0,550,40,"Total "+Money(services.Cart.TotalCents)+" USD",28,Ink,true);
        content=Scroll(body,0,64,1416,448);
        if(items.Count==0)Label("Empty cart",content,24,24,1300,60,"Your cart is empty. Add flights, hotels, restaurants or experiences.",23,Muted);
        for(int i=0;i<items.Count;i++)
        {
            var line=items[i];var card=style.Panel("Cart line "+line.id,content,0,i*150,1396,134);
            Label("Cart item title",card,20,12,1040,34,line.type+" · "+line.title,23,Ink,true);
            Label("Cart item dates",card,20,54,1000,30,line.startDate+" to "+line.endDate+" · "+line.quantity+" × "+line.units+" "+Unit(line.priceUnit),18,Muted);
            Label("Cart item amount",card,1080,10,290,32,Money(line.TotalCents),23,Ink,true);
            style.Control("Details "+line.id,card,20,88,170,34,"Details",Pale,Blue,17).onClick.AddListener(()=>ShowLine(line));
            if(line.type!=ProductType.Flight)
            {
                style.Control("Minus "+line.id,card,220,88,50,34,"−",Pale,Blue,19).onClick.AddListener(()=>ChangeQuantity(line,-1));
                style.Control("Plus "+line.id,card,290,88,50,34,"+",Pale,Blue,19).onClick.AddListener(()=>ChangeQuantity(line,1));
            }
            style.Control("Remove "+line.id,card,1180,80,190,42,"Remove",Pale,Blue,18).onClick.AddListener(()=>{var result=services.Cart.Remove(line.id);ShowCart();status.text=result.message;});
        }
        content.sizeDelta=new Vector2(0,Math.Max(448,items.Count*150));
        var pay=style.Control("Review shared payment",body,970,542,446,60,"Confirm Purchase",Blue,Color.white,22);
        pay.interactable=items.Count>0;pay.onClick.AddListener(ShowPayment);
        style.Control("Keep shopping",body,0,542,320,60,"Keep shopping",Pale,Blue,22).onClick.AddListener(ShowCatalog);
        if(flightFollowUp!=null)style.Control("Add return flight",body,340,542,580,60,flightFollowUpCaption,Pale,Blue,21).onClick.AddListener(()=>flightFollowUp?.Invoke());
    }
    void ChangeQuantity(JourneyCartLine line,int change){var result=services.Cart.SetQuantity(line.id,line.quantity+change);ShowCart();status.text=result.message;}
    static string Details(JourneyCartLine line) => line.type==ProductType.Flight ? (line.details??"").Replace("<b>","").Replace("</b>","") : line.details;
    void ShowLine(JourneyCartLine line)
    {
        Clear();style.Control("Back to cart",body,0,0,220,48,"Back to cart",Pale,Blue,20).onClick.AddListener(ShowCart);
        content=Scroll(body,0,76,1416,540);
        var label=Label("Item details",content,20,12,1360,100,line.title+"\n"+line.location+"\n"+line.startDate+" to "+line.endDate+"\n\n"+Details(line)+"\n\nTotal "+Money(line.TotalCents),22,Ink);
        Fit(label);
    }
    void ShowPayment()
    {
        Clear();Mode(1,"My Cart");quote=services.Cart.Quote;
        Label("Payment title",body,0,10,1400,52,"Review one payment for your whole cart",30,Ink,true);
        var list=Label("Payment items",body,0,86,1400,330,string.Join("\n",services.Cart.Items.Select(i=>i.type+" · "+i.title+" — "+Money(i.TotalCents))),22,Ink);
        ItineraryScroll.Wrap(list);ItineraryScroll.Refresh(list);
        Label("Payment total",body,0,432,1400,40,"Total: "+Money(services.Cart.TotalCents)+" USD · No fees or charges",27,Ink,true);
        Label("Payment explanation",body,0,480,1400,36,"Demo payment only. No card number, bank account or real money is used.",20,Muted);
        style.Control("Approve simulated payment",body,0,550,520,60,"Pay "+Money(services.Cart.TotalCents)+" (simulated)",Blue,Color.white,23).onClick.AddListener(()=>Pay(true));
        style.Control("Decline simulated payment",body,550,550,420,60,"Test declined payment",Pale,Blue,21).onClick.AddListener(()=>Pay(false));
        style.Control("Cancel shared payment",body,1000,550,416,60,"Back to cart",Pale,Blue,21).onClick.AddListener(ShowCart);
    }
    void Pay(bool approve)
    {
        var result=services.Cart.Checkout(quote,approve);
        if(result.success)ShowReceipt(services.Cart.History[0]);
        status.text=result.message;
    }
    public void ShowReceipts()
    {
        Clear();Mode(2,"My Cart");
        Label("My trips heading",body,0,0,1416,40,"My Trips · Purchase history",28,Ink,true);
        content=Scroll(body,0,64,1416,556);var receipts=services.Cart.History;
        if(receipts.Count==0)Label("Empty receipts",content,20,20,1300,60,"No trips yet. Your paid bookings and purchase history will appear here.",23,Muted);
        for(int i=0;i<receipts.Count;i++)
        {
            var receipt=receipts[i];var card=style.Panel("Receipt "+receipt.id,content,0,i*166,1396,150);
            Label("Receipt reference",card,20,16,1000,34,receipt.id+" · "+receipt.items.Count+" item(s) · "+Money(receipt.TotalCents),24,Ink,true);
            Label("Receipt date",card,20,60,1000,30,ReceiptDate(receipt.createdUtc)+" · "+TripTiming(receipt)+" · Paid (simulated)",18,Muted);
            Label("Receipt bookings",card,20,98,1080,32,string.Join(" · ",receipt.items.Select(i=>i.title)),18,Muted);
            style.Control("View "+receipt.id,card,1130,50,240,48,"Receipt & reviews",Blue,Color.white,20).onClick.AddListener(()=>ShowReceipt(receipt));
        }
        content.sizeDelta=new Vector2(0,Math.Max(556,receipts.Count*166));
    }
    static string ReceiptDate(string value) => DateTime.TryParse(value,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out var date)
        ? date.ToLocalTime().ToString("MMM d, yyyy",CultureInfo.InvariantCulture) : value;
    static string TripTiming(JourneyReceipt receipt)
    {
        bool past=receipt.items.Any(i=>ProductQuery.Date(i.endDate,out var d)&&d<DateTime.Today);
        bool current=receipt.items.Any(i=>!ProductQuery.Date(i.endDate,out var d)||d>=DateTime.Today);
        return past && current ? "Upcoming & past items" : past ? "Past items" : "Upcoming / current";
    }
    public void ShowReceipt(JourneyReceipt receipt)
    {
        var owned=services.Cart.History.FirstOrDefault(r=>r.id==receipt?.id);
        if(owned==null){ShowReceipts();status.text="This receipt is no longer available in your purchase history.";return;}
        Clear();Mode(2,"My Cart");
        var root=Rect("Purchase receipt page",body,0,0,1436,650);
        root.gameObject.AddComponent<JourneyReceiptView>().Build(style,services,owned,ShowReceipts,ShowReview);
    }
    void ShowReview(string receiptId,string itemId)
    {
        var receipt=services.Cart.History.FirstOrDefault(r=>r.id==receiptId);
        var item=receipt?.items.FirstOrDefault(i=>i.id==itemId);
        if(item==null){ShowReceipts();status.text="Only purchased items can be reviewed.";return;}
        Clear();Mode(2,"My Cart");
        var root=Rect("Purchase review page",body,0,0,1436,650);
        root.gameObject.AddComponent<PurchaseReviewPage>().Build(style,services,receipt,item,()=>ShowReceipt(receipt),message=>{ShowReceipt(receipt);status.text=message;});
    }
    void Mode(int selected,string title)
    {
        searchTabs.gameObject.SetActive(selected==0);cartTabs.gameObject.SetActive(selected!=0);
        if(selected==0)
        {
            string active=category==ProductType.Hotel?"Stays":category==ProductType.Restaurant?"Restaurants":"Activities";
            foreach(var button in searchTabs.GetComponentsInChildren<UnityEngine.UI.Button>())
            {
                bool chosen=button.name=="Search category "+active;
                button.targetGraphic.color=chosen?Blue:Pale;button.GetComponentInChildren<TMP_Text>().color=chosen?Color.white:Blue;
            }
            status.text="Book a stay, restaurant or activity on its own, or combine anything in My Cart.";
        }
        string[] names={"Open shared cart","Open receipts"};
        for(int i=0;i<names.Length;i++)
        {
            var button=cartTabs.Find(names[i]).GetComponent<UnityEngine.UI.Button>();
            button.targetGraphic.color=selected==i+1?Blue:Pale;
            button.GetComponentInChildren<TMP_Text>().color=selected==i+1?Color.white:Blue;
        }
        ViewChanged?.Invoke(title);
    }
    void Fit(TMP_Text label)
    {
        label.textWrappingMode=TextWrappingModes.Normal;Canvas.ForceUpdateCanvases();
        float height=label.GetPreferredValues(label.text,1360,0).y+40;label.rectTransform.sizeDelta=new Vector2(1360,height);content.sizeDelta=new Vector2(0,Math.Max(620,height+24));
    }
    RectTransform Scroll(Transform parent,float x,float y,float w,float h)
    {
        var viewport=Rect("List viewport",parent,x,y,w,h);viewport.gameObject.AddComponent<Image>().color=Color.clear;viewport.gameObject.AddComponent<RectMask2D>();
        var child=Rect("List content",viewport,0,0,w,h);child.anchorMin=Vector2.up;child.anchorMax=Vector2.one;child.sizeDelta=new Vector2(0,h);
        var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=child;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=45;
        var track=Rect("List scrollbar",viewport,w-16,0,12,h);track.gameObject.AddComponent<Image>().color=new Color32(225,230,240,255);
        var handle=Rect("Handle",track,0,0,12,h);handle.anchorMin=Vector2.zero;handle.anchorMax=Vector2.one;handle.offsetMin=handle.offsetMax=Vector2.zero;
        var handleImage=handle.gameObject.AddComponent<Image>();handleImage.color=new Color32(145,159,191,255);
        var bar=track.gameObject.AddComponent<Scrollbar>();bar.direction=Scrollbar.Direction.BottomToTop;bar.handleRect=handle;bar.targetGraphic=handleImage;
        scroll.verticalScrollbar=bar;scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
        return child;
    }
    TMP_InputField Input(string name,Transform parent,float x,float y,float w,float h,string placeholder,string value)
    {
        var rect=style.Shape(name,parent,x,y,w,h,Color.white);rect.GetComponent<Image>().raycastTarget=true;
        var field=rect.gameObject.AddComponent<TMP_InputField>();field.targetGraphic=rect.GetComponent<Image>();
        var viewport=Rect("Text area",rect,14,0,w-28,h);viewport.gameObject.AddComponent<RectMask2D>();
        var label=Label("Text",viewport,0,0,w-28,h,"",21,Ink);var hint=Label("Placeholder",viewport,0,0,w-28,h,placeholder,21,Muted);
        field.textViewport=viewport;field.textComponent=(TextMeshProUGUI)label;field.placeholder=hint;field.characterLimit=120;field.text=value;field.lineType=TMP_InputField.LineType.SingleLine;
        return field;
    }
    static TMP_Text Label(string name,Transform parent,float x,float y,float w,float h,string text,float size,Color color,bool bold=false)
    {
        var label=Text(name,parent,x,y,w,h,text,size,color,bold,TextAlignmentOptions.MidlineLeft);label.overflowMode=TextOverflowModes.Ellipsis;label.richText=false;return label;
    }
    static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {
        var rect=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;rect.gameObject.layer=parent.gameObject.layer;rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.up;rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);return rect;
    }
}
