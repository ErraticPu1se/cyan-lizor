using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace CyanPreview.Editor
{
    public static class UiRevisionChecks
    {
        public static void Run()
        {
            CheckLayoutAndContrast();
            CheckDetectionEdit();
            CheckTypographyAndOutline();
            string original=Localization.Language;
            try
            {
                Localization.SetLanguage("zh-CN");
                Require(Localization.Text("Settings")=="设置","Chinese translation");
                Require(Localization.Text("Start a scuffle")=="开始打斗测试","Chinese fight trigger");
                Require(Localization.Message("Test scuffle: Approaching")=="打斗测试：正在接近","Chinese fight status");
                Require(Localization.Text("untranslated-key")=="untranslated-key","English fallback");
                var pet=PetPreset.Capture("12345",new CompanionPreferences());
                pet.name="青蜥蜴测试名字"; pet.Validate();
                Require(JsonUtility.FromJson<PetPreset>(JsonUtility.ToJson(pet)).name==pet.name,"Chinese name round trip");
                var before=new CompanionPreferences {gameFolder="C:/example",muteAll=true,scale=1.5f};
                var restored=CompanionPreferences.Read(JsonUtility.ToJson(before),out _);
                Require(restored.gameFolder==before.gameFolder && restored.muteAll && restored.scale==before.scale,"Existing preferences");
                string message=Localization.Text("Saved: ")+"名字";
                Localization.SetLanguage("en");
                Require(Localization.Message(message)=="Saved: 名字","Deferred status switch preserved name");
                Localization.SetLanguage("unknown"); Require(Localization.Text("Settings")=="Settings","Unknown language fallback");
                Debug.Log("UI_LOCALIZATION_CHECKS_PASSED");
            }
            finally { Localization.SetLanguage(original); }
        }
        static void Require(bool value,string message) { if(!value) throw new Exception(message); }
        static void CheckDetectionEdit()
        {
            var root=new GameObject("Setup edit check"); root.SetActive(false);
            var app=root.AddComponent<PreviewApp>();
            const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            var folder=typeof(PreviewApp).GetField("gameFolder",flags);
            var input=typeof(PreviewApp).GetField("detectionInput",flags);
            var task=typeof(PreviewApp).GetField("detection",flags);
            var message=typeof(PreviewApp).GetField("setupMessage",flags);
            try
            {
                foreach(bool edited in new[]{false,true})
                {
                    input.SetValue(app,"old-folder"); folder.SetValue(app,edited?"user-edited-folder":"old-folder");
                    message.SetValue(app,"Looking in Steam libraries…");
                    task.SetValue(app,System.Threading.Tasks.Task.FromResult(new System.Collections.Generic.List<string>{"detected-folder"}));
                    typeof(PreviewApp).GetMethod("Update",flags).Invoke(app,null);
                    Require((string)folder.GetValue(app)==(edited?"user-edited-folder":"detected-folder"),"Detection overwrote user's edit");
                    Require(edited?message.GetValue(app)==null:message.GetValue(app)!=null,"Detection showed stale status after edit");
                    Require(task.GetValue(app)==null,"Completed detection was not released");
                }
                Debug.Log("UI_SETUP_EDIT_CHECKS_PASSED");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        static void CheckLayoutAndContrast()
        {
            var boundsMethod=typeof(PreviewApp).GetMethod("PanelBounds",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
            var shellMethod=typeof(PreviewApp).GetMethod("WindowBounds",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
            foreach(float dpi in new[]{1f,1.25f,1.5f,2f})
            foreach(var viewport in new[]{new Vector2(640,480),new Vector2(1120,840),new Vector2(1920,1080),new Vector2(2560,1440)})
            {
                var bounds=(Rect)boundsMethod.Invoke(null,new object[]{viewport.x/dpi,viewport.y/dpi});
                var shell=(Rect)shellMethod.Invoke(null,new object[]{viewport.x/dpi,viewport.y/dpi});
                float footerHeight=shell.width<620?108:72;
                float workspaceTop=shell.y+80, workspaceBottom=shell.yMax-footerHeight;
                Require(shell.y==16 && Mathf.Abs(shell.yMax-(viewport.y/dpi-16))<.01f,"App bars drift away from window edges");
                Require(bounds.x>=0 && bounds.xMax<=viewport.x/dpi && bounds.width<=1440,"Panel exceeds viewport");
                Require(bounds.y>=0 && bounds.yMax<=viewport.y/dpi,"Panel exceeds viewport height");
                Require(bounds.y>=workspaceTop && bounds.yMax<=workspaceBottom,"Workspace overlaps an app bar");
                Require(Mathf.Abs(bounds.center.x-viewport.x/dpi/2)<=.5f && Mathf.Abs(bounds.center.y-(workspaceTop+workspaceBottom)/2)<=.5f,"Workspace is not centred between app bars");
            }
            var normal=(Rect)boundsMethod.Invoke(null,new object[]{1120f,840f});
            var large=(Rect)boundsMethod.Invoke(null,new object[]{2560f,1440f});
            Require(large.width>normal.width && large.height>normal.height,"Workspace does not expand on a large display");
            Require(large.height<=880 && large.y>100,"Workspace does not remain bounded in the middle of a tall window");
            float previousWidth=((Rect)boundsMethod.Invoke(null,new object[]{319f,900f})).width;
            for(int width=320;width<=2600;width++)
            {
                var bounds=(Rect)boundsMethod.Invoke(null,new object[]{(float)width,900f});
                Require(bounds.width>=previousWidth && bounds.width-previousWidth<=1.01f,"Workspace jumps or shrinks while widening the window");
                previousWidth=bounds.width;
            }
            var previewMethod=typeof(PreviewApp).GetMethod("PreviewHeight",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
            float shortPreview=(float)previewMethod.Invoke(null,new object[]{700f,600f,0f});
            float tallPreview=(float)previewMethod.Invoke(null,new object[]{1000f,896f,0f});
            Require(shortPreview+340<=600 && tallPreview>shortPreview,"Preview does not leave room for editor actions");
            float expanded=(float)previewMethod.Invoke(null,new object[]{700f,600f,114f});
            Require(expanded<=shortPreview && expanded>=160,"Expanded editor controls crowd the preview");
            float minimum=float.MaxValue;
            foreach(var fill in new[]{PanelTheme.Accent,Color.Lerp(PanelTheme.Accent,Color.white,.12f),PanelTheme.Accent})
            for(int step=0;step<=10;step++)
            {
                var text=PanelTheme.FeedbackText(PanelTheme.OnPrimary,step/10f,true);
                float contrast=(Luminance(fill)+.05f)/(Luminance(text)+.05f);
                minimum=Mathf.Min(minimum,contrast);
                Require(contrast>=4.5f,"Primary text loses contrast during hover/focus");
            }
            Debug.Log("UI_LAYOUT_CHECKS_PASSED primary_min_contrast="+minimum.ToString("0.00"));
        }
        static float Luminance(Color color)
        {
            return .2126f*Linear(color.r)+.7152f*Linear(color.g)+.0722f*Linear(color.b);
        }
        static float Linear(float value) => value<=.04045f?value/12.92f:Mathf.Pow((value+.055f)/1.055f,2.4f);
        const string FontPath="Assets/Resources/Fonts/FusionPixel12.otf";
        public static void ImportFont()
        {
            var importer=(TrueTypeFontImporter)AssetImporter.GetAtPath(FontPath);
            importer.fontTextureCase=FontTextureCase.Dynamic;
            importer.fontRenderingMode=FontRenderingMode.HintedRaster;
            importer.fontSize=PanelTheme.BodySize;
            importer.includeFontData=true;
            importer.SaveAndReimport();
            CheckTypographyAndOutline();
        }
        static void CheckTypographyAndOutline()
        {
            var font=Resources.Load<Font>("Fonts/FusionPixel12");
            Require(font!=null,"Bundled pixel font missing");
            var importer=(TrueTypeFontImporter)AssetImporter.GetAtPath(FontPath);
            Require(importer.includeFontData && importer.fontRenderingMode==FontRenderingMode.HintedRaster,"Pixel font must be embedded and rasterized");
            var translations=(System.Collections.Generic.Dictionary<string,string>)typeof(Localization).GetField("Chinese",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).GetValue(null);
            var text="ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 白蜥蜴测试名字 × · ▾ ▴ − …";
            foreach(var pair in translations) text+=pair.Key+pair.Value;
            foreach(char c in new System.Collections.Generic.HashSet<char>(text))
                if(!char.IsWhiteSpace(c)) Require(font.HasCharacter(c),"Pixel font is missing UI glyph U+"+((int)c).ToString("X4"));
            var original=ScriptableObject.CreateInstance<GUISkin>();
            try
            {
                using(var theme=new PanelTheme(original))
                {
                    Require(theme.Title.fontSize==theme.PageTitle.fontSize,"Title roles differ in size");
                    foreach(var style in new[]{theme.Skin.label,theme.Skin.button,theme.Skin.textField,theme.Primary,theme.Selected,theme.Quiet})
                        Require(style.font==font && style.fontSize==PanelTheme.BodySize,"Body/control typography drift");
                    Require(theme.Small.fontSize==theme.Error.fontSize && theme.Small.fontSize==theme.Badge.fontSize,"Supporting text roles differ in size");
                    var outline=(GUIStyle)typeof(PanelTheme).GetField("hoverOutline",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(theme);
                    var texture=outline.normal.background;
                    Require(texture.GetPixel(0,0).a==0 && texture.GetPixel(12,12).a==0,"Hover outline fills corners or center");
                    Require(texture.GetPixel(12,0).a>.9f && texture.GetPixel(0,12).a>.9f,"Hover outline has missing edges");
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(original); }
            Debug.Log("UI_PIXEL_FONT_AND_OUTLINE_CHECKS_PASSED");
        }
        public static void Windows()
        {
            Run();
            string product=PlayerSettings.productName;
            try
            {
                PlayerSettings.productName="Lizor UI Checks";
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    scenes=new[]{"Assets/Scenes/Preview.unity"},target=BuildTarget.StandaloneWindows64,
                    locationPathName="Builds/UiRevision7/Lizor.exe",options=BuildOptions.None });
                if(report.summary.result!=BuildResult.Succeeded) throw new Exception("UI build failed");
                Debug.Log("UI_PLAYER_BUILD_PASSED");
            }
            finally { PlayerSettings.productName=product; AssetDatabase.SaveAssets(); }
        }
    }
}
