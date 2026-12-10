using System;
using System.IO;
using System.Linq;
using UnityEngine;
using static CyanPreview.ReferenceContext;
namespace CyanPreview.Editor
{
    public static class BlueSpeciesChecks
    {
        static void Check(bool value,string message) { if(!value) throw new Exception(message); }
        static void Near(float actual,float expected,string message) => Check(Mathf.Abs(actual-expected)<.0001f,message);
        public static void Verify()
        {
            using(var context=new ReferenceContext(Path.GetFullPath("local-data"))) Run(context);
        }
        public static void VerifyVoice()
        {
            using(var context=new ReferenceContext(Path.GetFullPath("local-data")))
                Voice(context);
        }
        static void Voice(ReferenceContext context)
        {
            var clip=context.LoadSound("LizardVoiceBlueA");
            clip.LoadAudioData(); var samples=new float[clip.samples*clip.channels];
            bool readable=clip.GetData(samples,0); float peak=0;
            foreach(float sample in samples) peak=Mathf.Max(peak,Mathf.Abs(sample));
            Check(readable && peak>.001f,"Blue regular voice contains no readable audio");
            var root=new GameObject("Blue normal voice check");
            try
            {
                using(var blue=new DesktopPet(context,root.transform,new DesktopPetConfiguration {key="blue-voice",species="blue",id="9320",sound=true},new Rect(-500,-300,1000,600),0))
                {
                    for(int i=0;i<100;i++) blue.Motion.Advance(.025f);
                    Check(blue.Motion.State==PetMotionState.Crawling,"Voice fixture did not settle");
                    var audio=blue.Audio;
                    Check(audio.Vocalize(),"Blue sample call rejected");
                    Check(root.GetComponentsInChildren<AudioSource>().Any(s=>s.clip==clip && s.volume>0),"Blue sample used the happy clip");
                    foreach(var source in root.GetComponentsInChildren<AudioSource>()) source.Stop();
                    Set(audio,"vocalCooldown",0f); Set(audio,"idleVoice",.1f);
                    Set(blue.Motion.Behavior,"Intent",PetIntent.Roaming);
                    uint revision=audio.VocalRevision;
                    audio.Advance(0); Check(audio.VocalRevision==revision,"Paused roaming produced a call");
                    audio.Enabled=false; audio.Advance(.25f);
                    Check(audio.VocalRevision==revision,"Muted roaming produced a call");
                    audio.Enabled=true; audio.Advance(.025f);
                    Check(audio.VocalRevision==revision+1,"Roaming starved Blue's normal voice");
                    Check(root.GetComponentsInChildren<AudioSource>().Any(s=>s.clip==clip && s.volume>0),"Roaming used the happy clip");
                    foreach(var source in root.GetComponentsInChildren<AudioSource>()) source.Stop();
                    Set(audio,"idleVoice",0f); audio.Advance(.25f);
                    Check(audio.VocalRevision==revision+1,"Roaming bypassed vocal cooldown");
                    Check(audio.PettingCall(),"Normal roaming call blocked the separate happy response");
                    Check(root.GetComponentsInChildren<AudioSource>().Any(s=>s.clip!=null && s.clip.name.StartsWith("LizardLoveVoiceGen")),"Blue happy response lost its clip");
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            Debug.Log("BLUE_NORMAL_ROAMING_VOICE_SAMPLE_MUTE_PAUSE_COOLDOWN_CHECK_PASSED");
        }
        public static void Run(ReferenceContext context)
        {
            var species=LizardSpecies.Find("blue");
            Check(LizardSpecies.AvailableIds.Contains("blue"),"Blue is missing from species selection");
            foreach(SurfaceKind kind in new[]{SurfaceKind.Wall,SurfaceKind.Ceiling,SurfaceKind.Pole,SurfaceKind.Background})
                Check(species.Movement.Supports(kind),"Blue lost climbing support: "+kind);
            Check(!species.Movement.CanPropel && !species.CanCamouflage && species.HeadLightRadius==0,"Blue inherited cyan/white-only abilities");
            Near(species.FearOf("cyan"),.2f,"Blue fear of cyan"); Near(species.FearOf("white"),.1f,"Blue fear of white");
            Check(species.FearOf("blue")==0 && LizardSpecies.Find("cyan").FearOf("blue")==0,"Fear leaked into ordinary rivalry");
            BiteTiming(species); TongueTiming(species);
            using(var blue=context.CreatePet("blue")) using(var duplicate=context.CreatePet("blue"))
            using(var cyan=context.CreatePet("cyan")) using(var white=context.CreatePet("white"))
            {
                cyan.Generate("9320"); white.Generate("9320"); string cyanSummary=cyan.Summary, whiteSummary=white.Summary;
                var root=new GameObject("Blue generation check");
                try
                {
                    using(var view=new SpriteMeshView(root.transform))
                    foreach(int seed in new[]{0,1,2,42,9320,12345,-1,int.MinValue,int.MaxValue})
                    {
                        var random=UnityEngine.Random.state;
                        blue.Generate(seed.ToString()); duplicate.Generate("ID.7."+seed);
                        Check(random.Equals(UnityEngine.Random.state),"Blue generation leaked random state");
                        Check(blue.Summary==duplicate.Summary && blue.EffectColor==duplicate.EffectColor && blue.PetId!=duplicate.PetId,"Blue interleaved/full-ID generation mismatch");
                        var expected=context.New("AbstractCreature+Personality",context.New("EntityID",-1,seed));
                        foreach(string trait in new[]{"energy","bravery","sympathy","dominance","nervous","aggression"})
                            Near((float)Get(Get(Get(blue.Lizard,"abstractPhysicalObject"),"personality"),trait),(float)Get(expected,trait),"Blue personality mismatch: "+trait);
                        var breed=Get(blue.Lizard,"lizardParams");
                        Near((float)Get(breed,"bodySizeFac"),.9f,"Blue body size");
                        Near((float)Get(breed,"jawOpenAngle"),105,"Blue jaw geometry");
                        Check((int)Get(breed,"tailSegments")==4 && (int)Get(breed,"tongueSegments")==5,"Blue used another species' segments");
                        var chunks=(Array)Get(blue.Lizard,"bodyChunks");
                        foreach(var chunk in chunks) { Near((float)Get(chunk,"rad"),7.2f,"Blue radius"); Near((float)Get(chunk,"mass"),1.4f/3,"Blue mass"); }
                        var motion=new PetMotion(blue,new BackgroundSurfaces(new Rect(-500,-300,1000,600)),42);
                        Near(motion.BodyLength,46.7f,"Motion replaced blue body spacing with cyan spacing");
                        Check(!motion.JumpTo(Vector2.right*100),"Blue gained cyan propulsion");
                        motion.Behavior.TaskTarget=motion.Position+Vector2.right*180;
                        var start=motion.Position;
                        for(int i=0;i<100;i++) { motion.Advance(.025f); blue.Draw(); view.Refresh(blue); }
                        Check(Vector2.Distance(start,motion.Position)>10,"Blue failed to crawl");
                        foreach(var mesh in root.GetComponentsInChildren<MeshFilter>()) foreach(var v in mesh.sharedMesh.vertices)
                            Check(!float.IsNaN(v.x) && !float.IsNaN(v.y) && !float.IsInfinity(v.x) && !float.IsInfinity(v.y),"Blue generated invalid vertices");
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(root); }
                cyan.Generate("9320"); white.Generate("9320");
                Check(cyanSummary==cyan.Summary && whiteSummary==white.Summary,"Blue changed cyan/white generation");
                Check(ReferenceEquals(blue.Textures,cyan.Textures),"Blue duplicated shared textures");
                Check(context.LoadSound(species.VoiceSound(0))!=null && context.LoadSound(species.AffectionSound(0))!=null && context.LoadSound(species.Tongue.ShotSound)!=null,"Blue sounds missing");
                var preset=PetPreset.Capture("9320",new CompanionPreferences()); preset.species="blue"; preset.Validate();
                Check(JsonUtility.FromJson<PetPreset>(JsonUtility.ToJson(preset)).species=="blue","Blue preset lost species");
            }
            Desktop(context);
            Voice(context);
            FearRelationships(context);
            Debug.Log("BLUE_SPECIES_GENERATION_PERSONALITY_MOVEMENT_BITE_TONGUE_MIXED_CHECK_PASSED");
        }
        static void BiteTiming(LizardSpecies species)
        {
            var bite=new PetBite(7,species.Biting);
            for(int i=0;i<30;i++) bite.Advance(.025f,true,false,false,false);
            bite.Advance(.025f,true,true,false,false,canLunge:false,rivalDistance:100);
            Check(bite.Jaw==1 && bite.CooldownTicks==14,"Blue approach did not open/rearm jaw");
            for(int i=0;i<13;i++) { bite.Advance(.025f,true,true,false,false,canLunge:false,rivalDistance:100); Check(!bite.JawReadyForBite,"Blue jaw readied before 14 open ticks"); }
            bite.Advance(.025f,true,true,false,false,canLunge:false,rivalDistance:100);
            Check(bite.JawReadyForBite,"Blue jaw failed to ready after 14 ticks");
            Set(bite,"lunge",20); int propulsion=0;
            for(int i=0;i<20;i++) { if(bite.Propelling) propulsion++; bite.Advance(.025f,true,true,true,false); }
            Check(propulsion==8 && bite.Recovering,"Blue lunge propulsion timing");
            for(int i=0;i<19;i++) { bite.Advance(.025f,true,true,false,false); Check(bite.Recovering,"Blue lunge recovery ended early"); }
            bite.Advance(.025f,true,true,false,false); Check(!bite.Recovering,"Blue lunge recovery exceeded 20 ticks");
            Check(LizardSpecies.Find("cyan").Biting.PropulsionTicks==10 && LizardSpecies.Find("white").Biting.RecoveryTicks==40,"New timing options changed existing defaults");
        }
        static void TongueTiming(LizardSpecies species)
        {
            var tongue=new PetTongue(species.Tongue);
            Check(!tongue.TryStart(Vector2.zero,Vector2.right,Vector2.right*141),"Blue used white tongue range");
            Check(!tongue.TryStartCurious(Vector2.zero,Vector2.right,Vector2.right*141,50),"Blue cursor tongue exceeded breed range");
            Check(tongue.TryStart(Vector2.zero,Vector2.right,Vector2.right*100),"Blue tongue did not aim");
            for(int i=0;i<9;i++) { tongue.Advance(.025f,Vector2.zero,Vector2.right,Vector2.right*100,()=>true); Check(tongue.Stage==TongueStage.Aiming,"Blue tongue warmed up early"); }
            tongue.Advance(.025f,Vector2.zero,Vector2.right,Vector2.right*100,()=>true);
            Check(tongue.Stage==TongueStage.Flying && tongue.Points.Length==5,"Blue tongue did not launch at 10 ticks with five segments");
            bool delivered=false;
            for(int i=0;i<150;i++) { tongue.Advance(.025f,Vector2.zero,Vector2.right,Vector2.right*100,()=>true); delivered|=tongue.Delivered; }
            Check(delivered && !tongue.Active,"Blue tongue failed to retrieve food and retract");
        }
        static void Desktop(ReferenceContext context)
        {
            var root=new GameObject("Blue desktop check"); var bounds=new Rect(-500,-300,1000,600);
            try
            {
                using(var blue=new DesktopPet(context,root.transform,new DesktopPetConfiguration {key="blue-check",species="blue",id="9320",sound=false},bounds,0))
                using(var cyan=new DesktopPet(context,root.transform,new DesktopPetConfiguration {key="cyan-check",species="cyan",id="9320",sound=false},bounds,1))
                {
                    Check(blue.Audio!=null && blue.Tongue!=null && blue.Camouflage==null,"Blue desktop setup failed");
                    blue.Tongue.TryStart(blue.Motion.MouthPosition,Vector2.right,blue.Motion.MouthPosition+Vector2.right*100);
                    for(int i=0;i<80;i++)
                    {
                        blue.Tongue.Advance(.025f,blue.Motion.MouthPosition,Vector2.right,blue.Motion.MouthPosition+Vector2.right*100,()=>true);
                        blue.Advance(.025f,false); cyan.Advance(.025f,false);
                    }
                    blue.Rebuild(new DesktopPetConfiguration {key="blue-check",species="blue",id="42",scale=2,sound=false},bounds,null);
                    blue.Advance(.025f,false); cyan.Advance(.025f,false);
                    Check(blue.Pet.Species.Id=="blue" && cyan.Pet.Species.Id=="cyan","Mixed rebuild changed species");
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        public static void Windows()
        {
            Verify();
            var report=UnityEditor.BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/Preview.unity"},
                "Builds/BlueSpecies1/Lizor.exe",UnityEditor.BuildTarget.StandaloneWindows64,UnityEditor.BuildOptions.None);
            Check(report.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded,"Blue preview build failed");
            Debug.Log("BLUE_PLAYER_BUILD_PASSED");
        }
        static void FearRelationships(ReferenceContext context)
        {
            foreach(string rivalSpecies in new[]{"cyan","white"})
            {
                var root=new GameObject("Blue species fear check"); root.SetActive(false);
                var host=root.AddComponent<DesktopApp>();
                var pets=(System.Collections.Generic.List<DesktopPet>)Get(host,"pets");
                var settings=new DesktopSettings {allowFighting=true}; Set(host,"settings",settings);
                try
                {
                    foreach(string species in new[]{"blue",rivalSpecies})
                    {
                        var pet=new DesktopPet(context,root.transform,new DesktopPetConfiguration {key=species,species=species,id="9320",scale=1,roam=false,sound=false},new Rect(-700,-400,1400,800),pets.Count);
                        pets.Add(pet); for(int i=0;i<80;i++) pet.Advance(.025f,false,false);
                    }
                    var blue=pets[0]; var rival=pets[1];
                    blue.Motion.ShiftWithSurface(-blue.Motion.Position);
                    rival.Motion.ShiftWithSurface(Vector2.right*60-rival.Motion.Position);
                    string personality=blue.Pet.Personality.ToString();
                    Call(host,"AdvanceScuffles",.025f);
                    Check(!blue.Conflict.Retreating && blue.Conflict.FearLevel>0,"Species fear did not begin gradually");
                    for(int i=0;i<80;i++) Call(host,"AdvanceScuffles",.025f);
                    Check(blue.Conflict.FearLevel>0 && !rival.Conflict.HasYielded,"Blue failed to notice "+rivalSpecies);
                    Check(blue.Bite.Jaw==0 && (!blue.Conflict.Retreating || blue.Motion.Behavior.TaskTarget.HasValue),"Fear retained attacking behavior or lost retreat route");
                    Check(blue.Pet.Personality.ToString()==personality,"Species fear overwrote seeded personality");
                    settings.allowFighting=false; Call(host,"AdvanceScuffles",.025f);
                    Check(!blue.Conflict.HasYielded,"Disabling encounters retained species fear retreat");
                }
                finally { Call(host,"ClearGrapples"); foreach(var pet in pets) pet.Dispose(); pets.Clear(); UnityEngine.Object.DestroyImmediate(root); }
            }
            Debug.Log("BLUE_CYAN_WHITE_FEAR_HOST_INTEGRATION_PASSED");
        }
    }
}
