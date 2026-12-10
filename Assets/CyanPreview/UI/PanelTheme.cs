using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyanPreview
{
    // Owned once by the panel; no per-frame texture allocation or global skin mutation.
    public sealed class PanelTheme : IDisposable
    {
        public static readonly Color Background = new Color(.075f,.085f,.10f);
        public static readonly Color Accent = new Color(.32f,.89f,.83f);
        public static readonly Color DividerColor = new Color(.24f,.29f,.32f);
        public static readonly Color OnPrimary = new Color(.045f,.11f,.12f);
        public static readonly Color HoverText = new Color(.85f,1,1);
        public const int TitleSize=24, HeadingSize=18, BodySize=16, CaptionSize=14;
        public readonly GUISkin Skin;
        public readonly GUIStyle Title, PageTitle, Small, Heading, Card, Primary, Selected, Quiet, Badge, Error;
        readonly Font pixelFont;
        readonly List<Texture2D> textures = new List<Texture2D>();
        readonly GUIStyle hoverOutline;
        public PanelTheme(GUISkin original)
        {
            Skin = UnityEngine.Object.Instantiate(original);
            pixelFont=Resources.Load<Font>("Fonts/FusionPixel12");
            if(pixelFont==null) throw new InvalidOperationException("Bundled UI font is missing.");
            Skin.font=pixelFont;
            var text = new Color(.89f,.92f,.94f);
            Skin.label.font=Skin.font; Skin.button.font=Skin.font; Skin.textField.font=Skin.font;
            Skin.label.fontSize=BodySize; Skin.label.fontStyle=FontStyle.Normal; Skin.label.normal.textColor=text; Skin.label.wordWrap=true;
            Skin.label.padding=new RectOffset(2,2,3,5);
            Skin.button = Button(new Color(.16f,.19f,.22f),text);
            Skin.textField = Button(new Color(.085f,.105f,.125f),text);
            Skin.textField.alignment=TextAnchor.MiddleLeft; Skin.textField.padding=new RectOffset(12,12,6,6); Skin.textField.wordWrap=false;
            Skin.textField.focused.background=Texture(new Color(.17f,.28f,.30f));
            Skin.textField.focused.textColor=text;
            Skin.horizontalSlider.normal.background=Texture(new Color(.20f,.24f,.27f));
            Skin.horizontalSlider.fixedHeight=6; Skin.horizontalSlider.margin=new RectOffset(2,2,12,12);
            Skin.horizontalSliderThumb.normal.background=Texture(Accent);
            Skin.horizontalSliderThumb.hover.background=Texture(Color.white);
            Skin.horizontalSliderThumb.active.background=Skin.horizontalSliderThumb.hover.background;
            Skin.horizontalSliderThumb.fixedWidth=14; Skin.horizontalSliderThumb.fixedHeight=14;
            Skin.horizontalSliderThumb.overflow=new RectOffset(0,0,4,4);
            Skin.verticalScrollbar.fixedWidth=9;
            Skin.verticalScrollbar.normal.background=Texture(Background);
            Skin.verticalScrollbarThumb.normal.background=Texture(new Color(.24f,.30f,.33f));
            Skin.verticalScrollbarUpButton.fixedHeight=Skin.verticalScrollbarDownButton.fixedHeight=0;
            Skin.horizontalScrollbar.fixedHeight=9;
            Skin.horizontalScrollbar.normal.background=Texture(Background);
            Skin.horizontalScrollbarThumb.normal.background=Texture(new Color(.24f,.30f,.33f));
            Skin.horizontalScrollbarThumb.hover.background=Skin.horizontalScrollbarThumb.active.background=Texture(Accent);
            Skin.horizontalScrollbarLeftButton.fixedWidth=Skin.horizontalScrollbarRightButton.fixedWidth=0;
            Title=new GUIStyle(Skin.label) {fontSize=TitleSize}; Title.normal.textColor=Accent;
            PageTitle=new GUIStyle(Skin.label) {fontSize=TitleSize};
            Heading=new GUIStyle(Skin.label) {fontSize=HeadingSize};
            Small=new GUIStyle(Skin.label) {fontSize=CaptionSize,wordWrap=true}; Small.normal.textColor=new Color(.62f,.69f,.73f);
            Card=new GUIStyle {normal={background=Texture(new Color(.115f,.135f,.16f))},border=new RectOffset(8,8,8,8),padding=new RectOffset(16,16,14,14),margin=new RectOffset(0,0,0,10)};
            Primary=Button(Accent,OnPrimary);
            Primary.hover.textColor=Primary.focused.textColor=Primary.active.textColor=OnPrimary;
            Selected=Button(new Color(.13f,.32f,.33f),Accent);
            Quiet=Button(Background,text);
            Badge=new GUIStyle(Selected) {fontSize=CaptionSize,alignment=TextAnchor.MiddleCenter};
            Error=new GUIStyle(Small); Error.normal.textColor=new Color(1f,.76f,.54f);
            hoverOutline=new GUIStyle {normal={background=Texture(Color.white,true)},border=new RectOffset(8,8,8,8)};
            Font.textureRebuilt+=SharpenFontAtlas;
            SharpenFontAtlas(pixelFont);
        }
        void SharpenFontAtlas(Font font)
        {
            if(font==pixelFont && font.material!=null && font.material.mainTexture!=null)
                font.material.mainTexture.filterMode=FilterMode.Point;
        }
        public static Color FeedbackText(Color normal,float amount,bool primary)
            => primary?OnPrimary:Color.Lerp(normal,HoverText,amount);
        GUIStyle Button(Color fill,Color text)
        {
            var s=new GUIStyle(Skin.button) {font=pixelFont,fontSize=BodySize,fontStyle=FontStyle.Normal,border=new RectOffset(8,8,8,8),padding=new RectOffset(12,12,8,8),margin=new RectOffset(2,2,4,4),alignment=TextAnchor.MiddleCenter,wordWrap=true};
            s.normal.background=Texture(fill); s.normal.textColor=text;
            s.hover.background=Texture(Color.Lerp(fill,Color.white,.12f)); s.hover.textColor=new Color(.85f,1,1);
            s.active.background=Texture(Color.Lerp(fill,Accent,.25f)); s.active.textColor=text;
            s.focused.background=Texture(Color.Lerp(fill,Accent,.2f)); s.focused.textColor=new Color(.85f,1,1);
            return s;
        }
        readonly Dictionary<GUIStyle,GUIStyle> feedbackStyles=new Dictionary<GUIStyle,GUIStyle>();
        readonly Dictionary<int,float> hover = new Dictionary<int,float>();
        int lastFocusedButton=-1;
        int pressedButton=-1;
        float pressedUntil;
        public bool Button(string text, params GUILayoutOption[] options) => Button(text,Skin.button,options);
        public bool Button(string text, GUIStyle style, params GUILayoutOption[] options)
        {
            var content=new GUIContent(text);
            var layout=new GUILayoutOption[options.Length+2]; layout[0]=GUILayout.MinHeight(40); layout[1]=GUILayout.MinWidth(0);
            Array.Copy(options,0,layout,2,options.Length);
            var rect=GUILayoutUtility.GetRect(content,style,layout);
            return Button(rect,text,style);
        }
        public bool Button(Rect rect,string text,GUIStyle style)
        {
            var content=new GUIContent(text);
            int id=GUIUtility.GetControlID(GUI.enabled?FocusType.Keyboard:FocusType.Passive);
            string name="lizor-button-"+id;
            GUI.SetNextControlName(name);
            bool focused=GUIUtility.keyboardControl==id;
            if(focused && Event.current.type==EventType.Repaint && lastFocusedButton!=id)
            { GUI.ScrollTo(rect); lastFocusedButton=id; }
            hover.TryGetValue(id,out float amount);
            bool pointerOver=rect.Contains(Event.current.mousePosition);
            bool active=GUI.enabled && (pointerOver || focused);
            if(Event.current.type==EventType.Repaint)
            {
                amount=Mathf.MoveTowards(amount,active?1:0,Time.unscaledDeltaTime*7);
                if(amount==0) hover.Remove(id); else hover[id]=amount;
            }
            if(!feedbackStyles.TryGetValue(style,out var feedback))
            {
                feedback=new GUIStyle(style);
                // Native hover backgrounds switch instantly; our text and rounded outline interpolate instead.
                feedback.hover.background=feedback.focused.background=feedback.active.background=style.normal.background;
                feedbackStyles.Add(style,feedback);
            }
            var color=FeedbackText(style.normal.textColor,GUI.enabled?amount:0,style==Primary);
            feedback.normal.textColor=feedback.hover.textColor=feedback.focused.textColor=feedback.active.textColor=color;
            bool clicked=GUI.Button(rect,content,feedback);
            if(GUI.enabled && focused && Event.current.type==EventType.KeyDown && (Event.current.keyCode==KeyCode.Space || Event.current.keyCode==KeyCode.Return))
            { clicked=true; Event.current.Use(); }
            if(clicked) { pressedButton=id; pressedUntil=Time.unscaledTime+.09f; }
            if(Event.current.type==EventType.Repaint)
            {
                if(GUI.enabled && amount>0)
                {
                    bool pressed=(pointerOver && Input.GetMouseButton(0)) || (pressedButton==id && Time.unscaledTime<pressedUntil);
                    float expansion=pressed?-.5f:1.5f*amount;
                    var border=new Rect(rect.x-expansion,rect.y-expansion,rect.width+2*expansion,rect.height+2*expansion);
                    var previous=GUI.color; GUI.color=new Color(.78f,1,1,amount);
                    hoverOutline.Draw(border,GUIContent.none,false,false,false,false);
                    GUI.color=previous;
                }
            }
            // Actions can replace controls at the same IMGUI ID (for example Add becomes Remove).
            if(clicked) { GUIUtility.keyboardControl=0; lastFocusedButton=-1; }
            return clicked;
        }
        Texture2D Texture(Color color,bool outlined=false)
        {
            const int size=24;
            var t=new Texture2D(size,size,TextureFormat.RGBA32,false) {hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear};
            for(int y=0;y<size;y++) for(int x=0;x<size;x++)
            {
                float dx=Mathf.Max(7-x,x-16),dy=Mathf.Max(7-y,y-16);
                float distance=new Vector2(Mathf.Max(0,dx),Mathf.Max(0,dy)).magnitude;
                var pixel=color;
                float outer=Mathf.Clamp01(8-distance);
                float inner=Mathf.Clamp01(7-distance);
                pixel.a*=outlined?outer-inner:outer; t.SetPixel(x,y,pixel);
            }
            t.Apply(); textures.Add(t); return t;
        }
        public void Dispose()
        {
            Font.textureRebuilt-=SharpenFontAtlas;
            foreach(var texture in textures) Release(texture);
            // The bundled font is a shared Resources asset, not owned by this panel.
            Release(Skin);
        }
        static void Release(UnityEngine.Object resource)
        {
            if(Application.isPlaying) UnityEngine.Object.Destroy(resource);
            else UnityEngine.Object.DestroyImmediate(resource);
        }
    }
}
