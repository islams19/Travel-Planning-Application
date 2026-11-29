using System;
using TMPro;
using TravelApp;
using UnityEngine;
using static CatalogUi;
using static ReceiptPresentation;
using UIButton=UnityEngine.UI.Button;

public sealed class PurchaseReviewPage : MonoBehaviour
{
    readonly UIButton[] ratings=new UIButton[5];
    int selectedRating;
    TMP_InputField comment;
    TMP_Text counter,validation,ratingDescription;
    UIButton submit;
    public void Build(DateSelectionPage style,AppServices services,JourneyReceipt receipt,JourneyCartLine item,Action back,Action<string> submitted)
    {
        var previous=services.Reviews.Find(receipt.id,item.id);selectedRating=previous?.rating??0;
        style.Control("Back to receipt",transform,0,0,230,44,"‹  Receipt",Pale,Blue,20).onClick.AddListener(()=>back());
        Label("Purchase review heading",transform,252,0,1164,44,previous==null?"Review your purchase":"Your purchase review",29,true);
        var panel=style.Panel("Review form",transform,0,70,1416,570);
        Label("Review purchased item",panel,28,22,1360,42,item.title,26,true);
        Label("Review purchase context",panel,28,74,1360,30,Dates(item)+" · "+receipt.id+" · Purchased",19,false,Muted);
        Label("Review rating caption",panel,28,126,1360,28,"Rating · 1 = poor, 5 = excellent",20,true);
        for(int i=0;i<5;i++)
        {
            int value=i+1;
            ratings[i]=style.Control("Review rating "+value,panel,28+i*116,172,100,50,value.ToString(),Pale,Blue,24);
            ratings[i].onClick.AddListener(()=>{selectedRating=value;Refresh();});
        }
        ratingDescription=Label("Selected review rating",panel,642,172,718,50,"",22,true,Blue);
        Label("Review comment caption",panel,28,248,1360,28,"Your review",20,true);
        comment=Input(style,"Purchase review text",panel,28,288,1360,152,"What went well, and what could be better?","");
        comment.lineType=TMP_InputField.LineType.MultiLineNewline;comment.characterLimit=JourneyReviewService.MaximumLength;
        comment.textComponent.alignment=TextAlignmentOptions.TopLeft;comment.textComponent.textWrappingMode=TextWrappingModes.Normal;comment.textComponent.overflowMode=TextOverflowModes.Overflow;
        comment.textComponent.margin=new Vector4(0,12,0,12);
        var hint=(TMP_Text)comment.placeholder;hint.alignment=TextAlignmentOptions.TopLeft;hint.textWrappingMode=TextWrappingModes.Normal;hint.margin=new Vector4(0,12,0,12);
        counter=Label("Review character count",panel,28,448,1360,26,"",16,false,Muted);counter.alignment=TextAlignmentOptions.Right;
        validation=Label("Review validation",panel,238,498,744,54,"",18,false,new Color32(168,49,54,255));validation.textWrappingMode=TextWrappingModes.Normal;
        style.Control("Cancel purchase review",panel,28,498,180,50,"Cancel",Pale,Blue,20).onClick.AddListener(()=>back());
        submit=style.Control("Submit purchase review",panel,1018,498,370,50,previous==null?"Submit review":"Update review",Blue,Color.white,22);
        submit.onClick.AddListener(()=>
        {
            var result=services.Reviews.Submit(receipt.id,item.id,selectedRating,comment.text);
            if(result.success)submitted(result.message);else validation.text=result.message;
        });
        comment.onValueChanged.AddListener(_=>Refresh());comment.text=previous?.text??"";Refresh();
    }
    void Refresh()
    {
        for(int i=0;i<ratings.Length;i++)
        {
            bool chosen=selectedRating==i+1;ratings[i].targetGraphic.color=chosen?Blue:Pale;ratings[i].GetComponentInChildren<TMP_Text>().color=chosen?Color.white:Blue;
        }
        ratingDescription.text=selectedRating==0?"Select your rating":selectedRating+" out of 5";
        counter.text=comment.text.Length+" / "+JourneyReviewService.MaximumLength;
        submit.interactable=selectedRating>=1&&selectedRating<=5&&!string.IsNullOrWhiteSpace(comment.text);
        submit.targetGraphic.color=submit.interactable?Blue:Pale;submit.GetComponentInChildren<TMP_Text>().color=submit.interactable?Color.white:Muted;
    }
}
