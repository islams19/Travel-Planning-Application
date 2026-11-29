using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using TravelApp;
using UnityEngine;
using UnityEngine.UI;
using static CatalogUi;
using static ReceiptPresentation;

// A read-only receipt: totals and booking choices always come from the paid snapshot.
public sealed class JourneyReceiptView : MonoBehaviour
{
    DateSelectionPage style;
    AppServices services;
    JourneyReceipt receipt;
    Action<string,string> review;
    RectTransform content;
    ScrollRect scroll;
    readonly HashSet<string> expanded = new HashSet<string>();

    public void Build(DateSelectionPage theme,AppServices app,JourneyReceipt paid,Action back,Action<string,string> writeReview)
    {
        style=theme;services=app;receipt=paid;review=writeReview;
        style.Control("Back to My Trips",transform,0,0,230,44,"‹  My Trips",Pale,Blue,20).onClick.AddListener(()=>back());
        Label("Receipt heading",transform,252,0,1164,44,"Purchase receipt",29,true);
        content=Scroll(transform,0,70,950,570);content.parent.name="Receipt scroll";content.name="Receipt items";
        scroll=content.GetComponentInParent<ScrollRect>();
        BuildSummary();DrawItems();
    }
    void BuildSummary()
    {
        var summary=style.Panel("Receipt summary",transform,978,70,438,468);
        Label("Order summary heading",summary,24,22,390,36,"Order summary",26,true);
        Label("Receipt item count",summary,24,78,390,28,receipt.items.Count+" purchased item(s)",19,false,Muted);
        Row(summary,130,"Subtotal",Money(receipt.TotalCents));
        Row(summary,174,"Additional fees",Money(0));
        style.Shape("Summary divider",summary,24,226,390,1,new Color32(220,228,240,255));
        Label("Total caption",summary,24,248,150,34,"Total paid",22,true);
        var total=Label("Receipt total",summary,24,288,390,52,Money(receipt.TotalCents)+" USD",32,true,Blue);
        total.enableAutoSizing=true;total.fontSizeMin=22;total.fontSizeMax=32;
        Label("Payment method",summary,24,362,390,30,"Demo payment · Approved",19,true);
        Label("Simulation notice",summary,24,400,390,46,"No real money was charged.",18,false,Muted).textWrappingMode=TextWrappingModes.Normal;
        int reviewed=services.Reviews.ForReceipt(receipt.id).Count;
        Label("Review progress",transform,998,560,400,72,reviewed+" of "+receipt.items.Count+" item(s) reviewed\nUse Write a review on a purchased item.",18,false,Muted).textWrappingMode=TextWrappingModes.Normal;
    }
    void Row(Transform root,float y,string caption,string value)
    {
        Label(caption,root,24,y,235,30,caption,20,false,Muted);
        Label(caption+" amount",root,252,y,162,30,value,20,true).alignment=TextAlignmentOptions.Right;
    }
    void DrawItems()
    {
        float previousY=content.anchoredPosition.y;
        foreach(Transform child in content){child.gameObject.SetActive(false);Destroy(child.gameObject);}
        var header=style.Panel("Receipt confirmation",content,0,0,920,156);
        style.Shape("Paid badge",header,24,22,100,34,Pale,2);
        Label("Paid status",header,24,22,100,34,"PAID",18,true,Blue).alignment=TextAlignmentOptions.Center;
        Label("Receipt confirmation title",header,144,20,752,38,"Thanks for your purchase",27,true);
        Label("Receipt reference",header,24,76,872,30,receipt.id,20,true);
        Label("Receipt purchased date",header,24,112,872,26,Purchased(receipt.createdUtc),18,false,Muted);
        float y=178;
        foreach(var item in receipt.items)
        {
            var ownReview=services.Reviews.Find(receipt.id,item.id);
            bool show=expanded.Contains(item.id);
            float detailHeight=0;
            // Measure the full itinerary before laying out the item; long connecting flights scroll naturally.
            if(show)
            {
                var measure=Label("Measure details",content,0,0,824,40,Details(item),19,false,Muted);
                measure.textWrappingMode=TextWrappingModes.Normal;
                detailHeight=Mathf.Max(58,measure.GetPreferredValues(Details(item),824,0).y+32);
                measure.gameObject.SetActive(false);Destroy(measure.gameObject);
            }
            float reviewHeight=ownReview==null?0:88;
            float height=302+reviewHeight+(show?detailHeight+20:0);
            var card=style.Panel("Receipt item "+item.id,content,0,y,920,height);
            style.Shape("Item category badge",card,24,20,162,30,Pale,2);
            Label("Receipt item type",card,24,20,162,30,Type(item.type),15,true,Blue).alignment=TextAlignmentOptions.Center;
            Label("Receipt item amount",card,664,18,232,36,Money(item.TotalCents),26,true).alignment=TextAlignmentOptions.Right;
            var title=Label("Receipt item title",card,24,64,872,54,item.title,24,true);title.textWrappingMode=TextWrappingModes.Normal;title.enableAutoSizing=true;title.fontSizeMin=20;title.fontSizeMax=24;
            Label("Receipt item dates",card,24,124,872,28,Dates(item),19,false,Muted);
            string choice=string.Join(" · ",new[]{item.optionName,string.IsNullOrEmpty(item.timeSlot)?null:item.timeSlot+" local"}.Where(v=>!string.IsNullOrEmpty(v)));
            Label("Receipt item choice",card,24,160,872,28,choice.Length>0?choice:item.location,19,false,Muted);
            Label("Receipt price calculation",card,24,196,872,28,Quantity(item),19);
            style.Control("Receipt details "+item.id,card,24,244,222,42,show?"Hide details":"Booking details",Pale,Blue,18).onClick.AddListener(()=>
            {
                if(!expanded.Add(item.id))expanded.Remove(item.id);DrawItems();
            });
            style.Control("Review purchase "+item.id,card,264,244,278,42,ownReview==null?"Write a review":"View / edit review",Blue,Color.white,18).onClick.AddListener(()=>review(receipt.id,item.id));
            float next=302;
            if(ownReview!=null)
            {
                Label("Your purchase rating",card,24,next,872,28,"Your review · "+ownReview.rating+" / 5",19,true,Blue);
                var preview=Label("Your review preview",card,24,next+34,872,42,ownReview.text,18,false,Muted);preview.textWrappingMode=TextWrappingModes.Normal;
                next+=88;
            }
            if(show)
            {
                var detail=style.Shape("Receipt detail panel",card,24,next,872,detailHeight,Pale,2);
                var text=Label("Receipt booking details",detail,24,16,824,detailHeight-32,Details(item),19,false,Muted);
                text.textWrappingMode=TextWrappingModes.Normal;text.alignment=TextAlignmentOptions.TopLeft;text.overflowMode=TextOverflowModes.Overflow;
            }
            y+=height+20;
        }
        content.sizeDelta=new Vector2(-20,Mathf.Max(570,y));
        Canvas.ForceUpdateCanvases();content.anchoredPosition=new Vector2(content.anchoredPosition.x,Mathf.Clamp(previousY,0,Mathf.Max(0,content.rect.height-scroll.viewport.rect.height)));
    }
}
