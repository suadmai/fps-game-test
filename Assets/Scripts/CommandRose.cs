using UnityEngine;
using UnityEngine.UI;

internal sealed class CommandRose
{
    internal static readonly string[] Labels = {"GO HERE","TAKE COVER","HOLD POSITION","RETREAT"};
    static readonly Color Ink = new Color(.035f,.075f,.105f,.91f);
    static readonly Color Amber = new Color(1f,.72f,.25f,1f);
    readonly RawImage[] slices = new RawImage[4];
    readonly Text[] names = new Text[4];
    readonly RectTransform root, wheel, dot;
    readonly Text message;
    readonly Texture2D wedge;
    readonly Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    float expires;

    internal CommandRose()
    {
        root = Panel("Squad orders",null,0,0);
        var canvas = root.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scale = root.gameObject.AddComponent<CanvasScaler>();
        scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution = new Vector2(1600,900);
        scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        wheel = Panel("Command wheel",root,520,520);
        wedge = new Texture2D(512,512,TextureFormat.RGBA32,false);
        var pixels = new Color32[512*512];
        for (int y=0;y<512;y++)
        for (int x=0;x<512;x++)
        {
            float dx=x-255.5f, dy=y-255.5f;
            float r=Mathf.Sqrt(dx*dx+dy*dy);
            float edge=Mathf.Min(Mathf.Min(r-76,248-r), (dy-Mathf.Abs(dx)-5)*.707f);
            pixels[y*512+x]=new Color(1,1,1,Mathf.Clamp01(edge+.5f));
        }
        wedge.SetPixels32(pixels);
        wedge.Apply(false,true);
        for(int i=0;i<4;i++)
        {
            var part=Panel(Labels[i],wheel,512,512);
            part.localRotation=Quaternion.Euler(0,0,-90*i);
            var image=part.gameObject.AddComponent<RawImage>();
            image.texture=wedge;
            image.raycastTarget=false;
            slices[i]=image;
        }
        for(int i=0;i<4;i++)
        {
            Vector2 direction=Quaternion.Euler(0,0,-90*i)*Vector3.up;
            names[i]=Label(wheel,Labels[i],19,direction*159);
        }
        Label(wheel,"RELEASE Q   /   CONFIRM      •      ESC   /   CANCEL",15,new Vector2(0,-282));
        dot=Panel("Direction",wheel,10,10);
        var pointer=dot.gameObject.AddComponent<Image>();
        pointer.raycastTarget=false;
        pointer.color=Amber;
        dot.localRotation=Quaternion.Euler(0,0,45);
        message=Label(root,"",18,new Vector2(0,-88));
        Clear();
    }

    static RectTransform Panel(string name,Transform parent,float width,float height)
    {
        var rect=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        rect.SetParent(parent,false);
        rect.sizeDelta=new Vector2(width,height);
        return rect;
    }

    Text Label(Transform parent,string title,int size,Vector2 position)
    {
        var rect=Panel(title,parent,540,42);
        rect.anchoredPosition=position;
        var text=rect.gameObject.AddComponent<Text>();
        text.font=font;
        text.fontSize=size;
        text.fontStyle=FontStyle.Bold;
        text.alignment=TextAnchor.MiddleCenter;
        text.raycastTarget=false;
        text.text=title;
        text.color=Color.white;
        rect.gameObject.AddComponent<Shadow>().effectColor=new Color(0,0,0,.75f);
        return text;
    }

    internal void Highlight(int selected,Vector2 cursor)
    {
        for(int i=0;i<4;i++)
        {
            slices[i].color=i==selected?Amber:Ink;
            names[i].color=i==selected?Ink:Color.white;
        }
        dot.anchoredPosition=cursor*65;
    }

    internal void Show() { message.gameObject.SetActive(false); wheel.gameObject.SetActive(true); }
    internal void Hide() { if (wheel) wheel.gameObject.SetActive(false); }
    internal void Clear() { Hide(); if (message) message.gameObject.SetActive(false); }
    internal void Notify(string value)
    {
        message.text=value;
        expires=Time.unscaledTime+1.3f;
        message.gameObject.SetActive(true);
    }
    internal void Tick()
    {
        if(message.gameObject.activeSelf && Time.unscaledTime>=expires) message.gameObject.SetActive(false);
    }
    internal void Dispose()
    {
        if(root) Object.Destroy(root.gameObject);
        Object.Destroy(wedge);
    }
}
