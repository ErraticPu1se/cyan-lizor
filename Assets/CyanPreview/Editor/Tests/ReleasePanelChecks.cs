using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static CyanPreview.ReferenceContext;

namespace CyanPreview.Editor
{
    public static class ReleasePanelChecks
    {
        static void Check(bool value,string message) { if(!value) throw new Exception(message); }
        public static void Verify()
        { using(var context=new ReferenceContext(Path.GetFullPath("local-data"))) Run(context); }
        public static void Mute(ReferenceContext context)
        {
            var root=new GameObject("Mute checks");
            try
            {
                var config=DesktopPetConfiguration.From(new DesktopSettings {id="9320",sound=true},"mute-check");
                using(var audible=new DesktopPet(context,root.transform,config,new Rect(-500,-300,1000,600),0))
                {
                    Check(audible.Audio!=null,"No audio instance for mute regression");
                    audible.Configure(config,false,true);
                    Check(!audible.Audio.Enabled && config.sound,"Global mute failed or overwrote sound setting");
                    audible.Configure(config,false,false); Check(audible.Audio.Enabled,"Unmute did not restore enabled audio");
                    config.sound=false; audible.Configure(config,false,false);
                    Check(!audible.Audio.Enabled,"Unmute enabled individually muted pet");
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        public static void Run(ReferenceContext context)
        {
            var root=new GameObject("Release panel checks"); root.SetActive(false);
            var app=root.AddComponent<PreviewApp>();
            string directory=Path.Combine(Path.GetTempPath(),"LizorReleaseChecks-"+Guid.NewGuid().ToString("N"));
            try
            {
                var primary=context.CreatePet("cyan"); primary.Generate("9320");
                Set(app,"context",context); Set(app,"reference",primary); Set(app,"id","9320"); Set(app,"appliedId","9320");
                Set(app,"view",new SpriteMeshView(root.transform));
                var store=new PetPresetStore(Path.Combine(directory,"pets.json"),PetPreset.Capture("9320",new CompanionPreferences()));
                Set(app,"presets",store); string original=File.ReadAllText(Path.Combine(directory,"pets.json"));
                Call(app,"ChooseDraftSpecies","white");
                Check(primary.Species.Id=="cyan" && primary.Seed==9320,"Browsing species changed primary pet");
                var draft=(PetPreset)Get(app,"addDraft"); draft.appearanceId="7205";
                Set(app,"draftPresetKey",store.Data.selected);
                Set(app,"speciesSelectorOpen",true);
                Call(app,"ChooseDraftSpecies","white");
                Check(ReferenceEquals(draft,Get(app,"addDraft")) && draft.appearanceId=="7205","Reselecting species erased draft ID");
                Check(!(bool)Get(app,"speciesSelectorOpen"),"Species choice did not close selector");
                var panelType=typeof(PreviewApp).GetNestedType("PetPanel",System.Reflection.BindingFlags.NonPublic);
                Call(app,"ShowPanel",Enum.Parse(panelType,"Presets"));
                Call(app,"ShowPanel",Enum.Parse(panelType,"Settings"));
                Check(ReferenceEquals(draft,Get(app,"addDraft")) && (string)Get(app,"selectedPetKey")=="primary","Closing drawer changed draft or live selection");
                Check((float)typeof(PreviewApp).GetMethod("SpeciesListHeight",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,new object[]{2})<180 && (float)typeof(PreviewApp).GetMethod("SpeciesListHeight",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,new object[]{30})==180,"Species list grows beyond its scroll viewport");
                Call(app,"AddDraftPet");
                var extra=(List<DesktopPetConfiguration>)Get(app,"extraPets");
                Check(extra.Count==1 && extra[0].species=="white","White draft was not added");
                Check(!(bool)Get(app,"fightingTestOpen"),"Debug section opens by default");
                Check(!(bool)Call(app,"RequestScuffle",true,false),"Disabled fighting accepted a debug request");
                Set(app,"allowFighting",true);
                Check(!(bool)Call(app,"RequestScuffle",false,false) && !(bool)Call(app,"RequestScuffle",true,true),"Stopped/paused pets accepted a debug request");
                Check((int)Get(app,"scuffleRequest")==0,"Blocked request changed command counter");
                Set(app,"scuffleFirst","removed-pet"); Set(app,"scuffleSecond","removed-pet");
                Check((bool)Call(app,"RequestScuffle",true,false),"Valid debug request rejected");
                var testSettings=(DesktopSettings)Call(app,"DesktopConfiguration");
                Check(testSettings.scuffleRequest==1 && testSettings.scuffleFirst!=testSettings.scuffleSecond
                    && Array.Exists(testSettings.pets,p=>p.key==testSettings.scuffleFirst)
                    && Array.Exists(testSettings.pets,p=>p.key==testSettings.scuffleSecond),"Fight selection/command missing from desktop settings");
                Set(app,"scuffleRequest",0); Set(app,"allowFighting",false);
                Check(primary.Species.Id=="cyan" && primary.Seed==9320,"Adding White replaced Cyan");
                Call(app,"AddDraftPet");
                Check(extra.Count==2 && extra[0].key!=extra[1].key,"Repeated appearance shares instance identity");
                extra[0].scale=2;
                Check(extra[1].scale!=2 && (float)Get(app,"desktopScale")!=2,"Editing one pet changed another");
                Call(app,"AddDraftPet"); Check(extra.Count==2,"Release pet cap bypassed");
                Call(app,"SelectLivePet",extra[0].key);
                Check((string)Get(app,"selectedPetKey")==extra[0].key,"Pet selection failed");
                Call(app,"RemoveActivePet",extra[0].key);
                Check((string)Get(app,"selectedPetKey")=="primary","Removing selection did not fall back to primary");
                Call(app,"RemoveActivePet","primary");
                Check((string)Get(app,"selectedPetKey")==extra[0].key,"Removing primary did not select remaining pet");
                Call(app,"RemoveActivePet",extra[0].key);
                Check(Get(app,"selectedPetKey")==null,"Empty roster retains removed selection");
                Call(app,"AddDraftPet"); Check(extra.Count==1,"Cannot add after removing last pet");
                Check(Get(app,"rightPanel").ToString()=="Pets" && (string)Get(app,"selectedPetKey")==extra[0].key,"Adding did not reveal/select new pet in My pets");
                Check(!(bool)typeof(PreviewApp).GetProperty("CanAddPreview",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(app),"Editing a live pet offers accidental duplicate addition");
                Call(app,"AddPresetToPets","missing-preset"); Check(extra.Count==1,"Missing preset added stale preview");
                Call(app,"AddPresetToPets",store.Data.selected);
                Check(extra.Count==2 && extra[1].id==store.Data.Current.appearanceId,"Direct preset addition failed");
                Call(app,"AddPresetToPets",store.Data.selected);
                Check(extra.Count==3 && extra[1].key!=extra[2].key,"Duplicate preset did not create independent pet");
                Call(app,"AddPresetToPets",store.Data.selected); Check(extra.Count==3,"Direct preset addition bypassed cap");
                Call(app,"RemoveActivePet",extra[2].key); Call(app,"RemoveActivePet",extra[1].key);
                var remainingId=extra[0].id;
                Call(app,"LoadPresetPreview",store.Data.selected);
                Check((bool)Get(app,"browsing") && extra.Count==1 && extra[0].id==remainingId,"Loading a preset changed a desktop pet");
                Check(((ReferenceBridge)Get(app,"draftPreview")).Seed==9320,"Preset was not rendered in isolated preview");
                Set(app,"presetFilter","white");
                Check(!(bool)Call(app,"PresetMatches",store.Data.Current),"White filter includes Cyan preset");
                Set(app,"presetFilter","all");
                Check((bool)Call(app,"PresetMatches",store.Data.Current),"All filter excludes preset");
                Check((float)Get(app,"depth")==0,"Preset preview did not default to overhead");
                var fitCamera=new GameObject("Preview fit test").AddComponent<Camera>();
                Set(app,"previewCamera",fitCamera);
                float desktopScale=(float)Get(app,"desktopScale");
                Call(app,"FitPreview",600f,300f);
                var texture=(RenderTexture)Get(app,"previewTexture");
                Check(texture.width==600 && texture.height==300 && fitCamera.aspect==2,"Preview does not match panel aspect");
                var framed=(Bounds)Get(app,"previewBounds");
                Check(framed.size.x>40 && framed.size.x<500 && Mathf.Abs(framed.center.x)<250 && fitCamera.orthographicSize<200,"Parked sprite made Cyan preview tiny");
                using(var white=context.CreatePet("white"))
                using(var whiteView=new SpriteMeshView(root.transform))
                {
                    white.Generate("24556"); white.Pose(0,0); white.Draw(); whiteView.Refresh(white);
                    var whiteBounds=whiteView.VisibleBounds();
                    Check(whiteBounds.size.x>40 && whiteBounds.size.x<500 && Mathf.Abs(whiteBounds.center.x)<250,"Parked sprite made White preview tiny");
                }
                float size=fitCamera.orthographicSize;
                Call(app,"RefreshPreview"); Call(app,"FitPreview",600f,300f);
                Check(ReferenceEquals(texture,Get(app,"previewTexture")) && fitCamera.orthographicSize==size,"Animation reallocates or changes preview framing");
                Call(app,"FitPreview",300f,600f);
                Check(fitCamera.orthographicSize>=size && (float)Get(app,"desktopScale")==desktopScale,"Narrow preview clips body or changes desktop size");
                size=fitCamera.orthographicSize;
                Call(app,"FitPreview",float.NaN,0f);
                Check(fitCamera.orthographicSize==size,"Invalid preview size reached camera");
                Set(app,"previewCamera",null); UnityEngine.Object.DestroyImmediate(fitCamera.gameObject);
                Set(app,"depth",.7f);
                Call(app,"SelectLivePet",extra[0].key);
                Check(!(bool)Get(app,"browsing") && (float)Get(app,"depth")==0,"Live pet selection did not reset overhead preview");
                Set(app,"muteAll",true);
                var muted=(DesktopSettings)Call(app,"DesktopConfiguration");
                Check(muted.muteAll && muted.pets[0].sound==extra[0].sound,"Global mute overwrote individual sound preference");
                Set(app,"muteAll",false);
                Check(File.ReadAllText(Path.Combine(directory,"pets.json"))==original,"Browsing/adding/removing overwrote saved presets");
                var settings=(DesktopSettings)Call(app,"DesktopConfiguration");
                Check(!settings.showAttentionLabels && settings.feedRequest==0 && settings.scuffleRequest==0,"Release configuration enables prototype controls");
                Check(!(bool)Call(app,"RequestScuffle",true,false),"Single-pet roster accepted a test fight");
                // Explicit saving can update the preview's preset without changing startup selection or live pets.
                Call(app,"LoadPresetPreview",store.Data.selected);
                var saveDraft=(PetPreset)Get(app,"addDraft"); saveDraft.name="New preview preset";
                string startup=store.Data.selected;
                Call(app,"SaveDraftPreset",true);
                Check(store.Data.pets.Count==2 && store.Data.selected==startup && extra[0].id==remainingId,"Saving new draft changed live or startup selection");
                saveDraft.name="Updated preview preset"; Call(app,"SaveDraftPreset",false);
                Check(store.Data.pets.Count==2 && store.Data.pets[1].name==saveDraft.name,"Update preset duplicated or missed draft");

            }
            finally
            {
                Set(app,"context",null); Call(app,"OnDestroy"); UnityEngine.Object.DestroyImmediate(root);
                if(Directory.Exists(directory)) Directory.Delete(directory,true);
            }
            var host=new GameObject("Disabled feeding check"); host.SetActive(false);
            var desktop=host.AddComponent<DesktopApp>();
            Call(desktop,"BeginFeeding");
            Check(((SharedFood)Get(desktop,"food")).Owner==FoodOwner.None,"Legacy feeding entry remains enabled");
            UnityEngine.Object.DestroyImmediate(host);
            Debug.Log("RELEASE_PANEL_CHECKS_PASSED");
        }
    }
}
