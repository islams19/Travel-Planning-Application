using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static DateSelectionPage;

internal static class CatalogUi
{
    internal static readonly Color Blue=new Color32(47,80,247,255), Pale=new Color32(235,240,255,255), Ink=new Color32(29,40,59,255), Muted=new Color32(96,113,139,255);
    internal static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {
        var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;r.gameObject.layer=parent.gameObject.layer;r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=r.pivot=Vector2.up;r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;
    }
    internal static TMP_Text Label(string name,Transform parent,float x,float y,float w,float h,string value,float size=20,bool bold=false,Color? color=null)
    {
        var t=Text(name,parent,x,y,w,h,value,size,color??Ink,bold,TextAlignmentOptions.MidlineLeft);t.richText=false;t.overflowMode=TextOverflowModes.Ellipsis;return t;
    }
    internal static TMP_InputField Input(DateSelectionPage style,string name,Transform parent,float x,float y,float w,float h,string hint,string value)
    {
        var r=style.Shape(name,parent,x,y,w,h,Color.white,2);var image=r.GetComponent<Image>();image.raycastTarget=true;
        var edge=r.gameObject.AddComponent<Outline>();edge.effectColor=new Color32(220,228,240,255);edge.effectDistance=new Vector2(1,-1);
        var input=r.gameObject.AddComponent<TMP_InputField>();input.targetGraphic=image;
        var area=Rect("Text area",r,14,0,w-28,h);area.gameObject.AddComponent<RectMask2D>();
        input.textViewport=area;input.textComponent=(TextMeshProUGUI)Label("Text",area,0,0,w-28,h,"",21);
        input.placeholder=Label("Placeholder",area,0,0,w-28,h,hint,20,false,Muted);
        input.characterLimit=120;input.lineType=TMP_InputField.LineType.SingleLine;input.text=value;return input;
    }
    internal static RectTransform Scroll(Transform parent,float x,float y,float w,float h)
    {
        var view=Rect("Catalog results scroll",parent,x,y,w,h);view.gameObject.AddComponent<Image>().color=Color.clear;view.gameObject.AddComponent<RectMask2D>();
        var content=Rect("Catalog results",view,0,0,w-20,h);content.anchorMin=Vector2.up;content.anchorMax=Vector2.one;content.sizeDelta=new Vector2(-20,h);
        var scroll=view.gameObject.AddComponent<ScrollRect>();scroll.viewport=view;scroll.content=content;scroll.horizontal=false;scroll.scrollSensitivity=45;scroll.movementType=ScrollRect.MovementType.Clamped;
        var track=Rect("Scrollbar",view,w-12,0,10,h);track.gameObject.AddComponent<Image>().color=new Color32(225,230,240,255);
        var handle=Rect("Handle",track,0,0,10,h);handle.anchorMin=Vector2.zero;handle.anchorMax=Vector2.one;handle.offsetMin=handle.offsetMax=Vector2.zero;
        var image=handle.gameObject.AddComponent<Image>();image.color=new Color32(145,159,191,255);
        var bar=track.gameObject.AddComponent<Scrollbar>();bar.direction=Scrollbar.Direction.BottomToTop;bar.handleRect=handle;bar.targetGraphic=image;
        scroll.verticalScrollbar=bar;scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;return content;
    }
}
