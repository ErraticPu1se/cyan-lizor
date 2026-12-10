using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static CyanPreview.ReferenceContext;
namespace CyanPreview.Editor
{
    public static class PredationChecks
    {
        static void Check(bool value,string message) { if(!value) throw new Exception(message); }
        sealed class Fixture : IDisposable
        {
            public readonly GameObject Root;
            public readonly DesktopApp Host;
            public readonly List<DesktopPet> Pets;
            public readonly DesktopSettings Settings=new DesktopSettings {allowFighting=true};
            public readonly Rect Area=new Rect(-600,-350,1200,700);
            public DesktopPet Hunter=>Pets[0]; public DesktopPet Prey=>Pets[1];
            public List<PetPredation> Captures=>(List<PetPredation>)Get(Host,"predations");
            public Fixture(ReferenceContext context)
            {
                Root=new GameObject("Predation regression"); Root.SetActive(false); Host=Root.AddComponent<DesktopApp>();
                Set(Host,"settings",Settings); Pets=(List<DesktopPet>)Get(Host,"pets");
                foreach(string species in new[]{"cyan","blue","cyan"})
                {
                    var pet=new DesktopPet(context,Root.transform,new DesktopPetConfiguration {key="predation-"+Pets.Count,species=species,id="9320",scale=species=="blue"?1:1.5f,roam=false,sound=false},Area,Pets.Count);
                    Pets.Add(pet); for(int i=0;i<80;i++) pet.Advance(.025f,false,false);
                }
                Hunter.Motion.ShiftWithSurface(Hunter.Local(new Vector2(-120,Area.yMin+24))-Hunter.Motion.Position);
                Prey.Motion.ShiftWithSurface(Prey.Local(Hunter.Motion.BitePoint*Hunter.Config.scale)-Prey.Motion.Position);
                Pets[2].Motion.ShiftWithSurface(Pets[2].Local(new Vector2(500,100))-Pets[2].Motion.Position);
            }
            public void Tick() => Call(Host,"SimulatePets",.025f);
            public void Image(string name)
            {
                string folder=Path.GetFullPath("Logs/predation"); Directory.CreateDirectory(folder);
                foreach(var pet in Pets) pet.Draw();
                Root.SetActive(true);
                try { Call(typeof(RenderingPerformanceChecks),"Capture",Pets,folder,name); }
                finally { Root.SetActive(false); }
            }
            public PetPredation Capture()
            {
                Check((bool)Call(Host,"TryCapturePrey",Hunter,Prey,0),"Eligible Cyan failed to capture Blue");
                return Captures[0];
            }
            public void Dispose()
            { Call(Host,"CancelPredations"); Call(Host,"ClearGrapples"); foreach(var p in Pets) p.Dispose(); Pets.Clear(); UnityEngine.Object.DestroyImmediate(Root); }
        }
        public static void Verify() { using(var context=new ReferenceContext(Path.GetFullPath("local-data"))) Run(context); }
        public static void Run(ReferenceContext context)
        {
            Check(LizardSpecies.Find("cyan").PreyInterestIn("blue")==.15f && LizardSpecies.Find("blue").FearOf("cyan")==.2f,"Original prey/fear weights changed");
            Check(LizardSpecies.Find("white").PreyInterestIn("blue")==0 && LizardSpecies.Find("blue").PreyInterestIn("blue")==0,"Predation leaked into other relationships");
            using(var f=new Fixture(context))
            {
                var personality=f.Prey.Pet.Personality.ToString();
                // Keep this reaction check outside bite contact; capture has its own checks below.
                f.Prey.Motion.ShiftWithSurface(Vector2.right*120);
                var fight=new PetScuffle(); fight.TryStartManual(); fight.HunterKey=f.Hunter.Config.key;
                for(int i=0;i<10;i++) Call(f.Host,"AdvanceHunt",fight,f.Hunter,f.Prey,.025f);
                Check(f.Prey.Conflict.Retreating && f.Hunter.Motion.RivalTarget.HasValue && f.Hunter.Motion.RivalPursuingCarrier,"Fear stopped the hunter pursuing");
                Check(f.Prey.Pet.Personality.ToString()==personality,"Hunt replaced Blue personality");
                f.Settings.paused=true; var before=f.Hunter.WorldPosition; for(int i=0;i<40;i++) f.Tick();
                Check(f.Hunter.WorldPosition==before,"Paused hunt moved");
            }
            using(var f=new Fixture(context))
            {
                int hunting=0;
                for(int i=0;i<100;i++) { var fight=new PetScuffle(); fight.TryStartManual(); Call(f.Host,"ChooseHunt",fight,f.Hunter,f.Prey); if(fight.HunterKey!=null) hunting++; }
                Check(hunting>0 && hunting<70,"Weak prey preference became impossible or compulsory");
            }
            bool caughtDuringHunt=false;
            for(int attempt=0;attempt<6 && !caughtDuringHunt;attempt++) using(var f=new Fixture(context))
            {
                var fight=new PetScuffle(); fight.TryStartManual(); fight.HunterKey=f.Hunter.Config.key;
                ((Dictionary<string,PetScuffle>)Get(f.Host,"scuffles")).Add(f.Hunter.Config.key+"|"+f.Prey.Config.key,fight);
                for(int i=0;i<420 && fight.Active && f.Captures.Count==0;i++) f.Tick();
                caughtDuringHunt=f.Captures.Count>0;
                if(caughtDuringHunt) f.Image("hunt-capture");
            }
            Check(caughtDuringHunt,"Actual hunting movement/bites never captured fleeing Blue");
            using(var f=new Fixture(context))
            {
                var capture=f.Capture();
                Check(!(bool)Call(f.Host,"TryCapturePrey",f.Pets[2],f.Prey,0),"Two Cyans claimed the same Blue");
                Check(!PetContacts.Available(f.Prey) && !PetContacts.Available(f.Hunter),"Carried pair remained available to other fights");
                Call(f.Host,"EscapeGrip",capture.Grip); f.Tick();
                Check(f.Captures.Count==0 && !f.Prey.PredationBusy && !f.Hunter.Motion.CarryingPrey && !f.Prey.HiddenForRespawn,"Escape left a carrying or hidden pet");
            }
            using(var f=new Fixture(context))
            {
                var capture=f.Capture(); Set(capture.Grip,"escapeTicks",int.MaxValue);
                string id=f.Prey.Pet.PetId.ToString(),appearance=f.Prey.Config.id,personality=f.Prey.Pet.Personality.ToString();
                float lowest=f.Hunter.WorldPosition.y;
                int ticks=0;
                for(;ticks<8000 && !capture.Consumed && f.Captures.Count>0;ticks++)
                {
                    f.Tick(); lowest=Mathf.Min(lowest,f.Hunter.WorldPosition.y);
                    if(ticks==1) f.Image("carrying");
                    if(ticks%400==0) Debug.Log("PREDATION_ROUTE tick="+ticks+" stage="+capture.Route.Stage+" hunter="+f.Hunter.WorldPosition+" prey="+f.Prey.WorldPosition);
                }
                Check(capture.Consumed && f.Prey.HiddenForRespawn,"Actual carry failed to reach/consume in den; ticks="+ticks+" stage="+capture.Route.Stage+" lowest="+lowest);
                Check(lowest<f.Area.yMin-300 && capture.RespawnTicks==400,"Consumption occurred without entering den or with wrong timer");
                f.Settings.paused=true; for(int i=0;i<500;i++) f.Tick();
                Check(capture.RespawnTicks==400 && f.Prey.HiddenForRespawn,"Pause advanced respawn"); f.Settings.paused=false;
                for(int i=0;i<399;i++) f.Tick();
                Check(f.Prey.HiddenForRespawn && capture.RespawnTicks==1,"Blue respawned before ten seconds");
                f.Tick();
                Check(!f.Prey.HiddenForRespawn && f.Prey.Motion.State==PetMotionState.Airborne && f.Prey.WorldPosition.y>f.Area.yMax-80,"Blue did not fall from top at ten seconds");
                Check(f.Prey.Pet.PetId.ToString()==id && f.Prey.Config.id==appearance && f.Prey.Pet.Personality.ToString()==personality,"Respawn changed Blue identity");
                Check(f.Prey.PredationCooldown>0 && !f.Prey.Motion.Grappling,"Respawn retained grip or lost recovery protection");
                f.Image("respawn");
                float top=f.Prey.WorldPosition.y; for(int i=0;i<8;i++) f.Tick(); Check(f.Prey.WorldPosition.y<top,"Respawned Blue did not descend");
                for(int i=0;i<8000 && !capture.HunterReturned;i++) f.Tick();
                Check(capture.HunterReturned && !f.Hunter.Den.Active && !f.Hunter.PredationBusy,"Cyan failed to emerge from den");
                Debug.Log("PREDATION_PHYSICAL_CARRY_CONSUME_RESPAWN_RETURN_PASSED ticks="+ticks);
            }
            using(var f=new Fixture(context))
            {
                var capture=f.Capture(); capture.RespawnTicks=400; f.Prey.SetRespawnHidden(true);
                Check(!f.Prey.Contains(f.Prey.WorldPosition),"Hidden Blue remained clickable");
                var snapshot=DesktopPointerSnapshot.Capture(new[]{f.Prey},new SharedFood(),new Rect(0,0,1200,700),false);
                var point=new Vector2(600+f.Prey.WorldPosition.x,350-f.Prey.WorldPosition.y);
                Check(!snapshot.Contains(point.x,point.y),"Hidden Blue remained in native hit snapshot");
                f.Settings.allowFighting=false; f.Tick();
                Check(!f.Prey.HiddenForRespawn && f.Captures.Count==0 && !f.Hunter.Den.Active,"Disabling encounters stranded hidden prey");
            }
            using(var f=new Fixture(context))
            {
                f.Capture(); var removed=f.Hunter; f.Pets.Remove(removed); f.Tick();
                Check(f.Captures.Count==0 && !f.Pets[0].PredationBusy,"Removing carrier stranded prey"); removed.Dispose();
            }
            using(var f=new Fixture(context))
            {
                f.Capture(); f.Prey.Rebuild(f.Prey.Config,f.Area,Vector2.zero); f.Tick();
                Check(f.Captures.Count==0 && !f.Hunter.PredationBusy && !f.Prey.HiddenForRespawn,"Rebuilding prey retained an obsolete grip");
            }
            Debug.Log("CYAN_BLUE_PREDATION_CHECKS_PASSED");
        }
        public static void Windows()
        {
            Verify(); PreviewBuild.CreateScene();
            var report=UnityEditor.BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/Preview.unity"},"Builds/Predation1/Lizor.exe",UnityEditor.BuildTarget.StandaloneWindows64,UnityEditor.BuildOptions.None);
            Check(report.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded,"Predation player build failed");
            Debug.Log("PREDATION_PLAYER_BUILD_PASSED");
        }
    }
}
