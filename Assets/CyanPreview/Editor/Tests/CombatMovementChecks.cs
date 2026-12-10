using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static CyanPreview.ReferenceContext;
namespace CyanPreview.Editor
{
    public static class CombatMovementChecks
    {
        static void Check(bool value,string message) { if(!value) throw new Exception(message); }
        public static void Verify()
        {
            BiteReadinessChecks.Run();
            using(var context=new ReferenceContext(Path.GetFullPath("local-data")))
            {
                Run(context); AggressionChecks.Run(context); GrappleChecks.Run(context); GrappleEscapeChecks.Run(context); ContactBiteChecks.Run(context); CombatApproachChecks.Run(context); ContactBiteChecks.Pursuit(context);
                MultiplePetChecks.CarrierCompetition(context);
                FightDistanceChecks.Run(context);
            }
            Debug.Log("COMBAT_MOVEMENT_VERIFICATION_PASSED");
        }
        public static void Windows()
        {
            UiRevisionChecks.Run(); ReleasePanelChecks.Verify();
            Verify(); Capture();
            var report=UnityEditor.BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/Preview.unity"},
                "Builds/CombatMovement8/Lizor.exe",UnityEditor.BuildTarget.StandaloneWindows64,UnityEditor.BuildOptions.None);
            Check(report.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded,"Combat preview build failed");
            Debug.Log("COMBAT_PLAYER_BUILD_PASSED");
        }
        // Reproducible frames of the real host/motion/render loop, in reading order at 0.25 s intervals.
        public static void Capture()
        {
            using(var context=new ReferenceContext(Path.GetFullPath("local-data")))
            {
                var root=new GameObject("Combat capture"); var host=root.AddComponent<DesktopApp>();
                var native=new WindowsDesktop(System.Diagnostics.Process.GetCurrentProcess().Id);
                var settings=new DesktopSettings {allowFighting=true,sound=false,roam=false,jumps=false,scale=1};
                Set(host,"native",native); Set(host,"settings",settings);
                var pets=(List<DesktopPet>)Get(host,"pets");
                var cameraObject=new GameObject("Combat camera"); cameraObject.transform.SetParent(root.transform,false);
                var camera=cameraObject.AddComponent<Camera>(); camera.orthographic=true; camera.orthographicSize=100;
                camera.transform.position=new Vector3(0,0,-10); camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.12f,.16f,.19f);
                var target=new RenderTexture(400,200,24); camera.targetTexture=target;
                var sheet=new Texture2D(2400,1600,TextureFormat.RGB24,false); var previous=RenderTexture.active;
                try
                {
                    for(int i=0;i<2;i++)
                    {
                        var config=DesktopPetConfiguration.From(settings,i==0?"capture-cyan":"capture-white");
                        config.species=i==0?"cyan":"white"; config.id=i==0?"9320":"12345"; config.climbingMode=ClimbingMode.EdgesAndBackgrounds;
                        var p=new DesktopPet(context,root.transform,config,new Rect(-500,-300,1000,600),i); pets.Add(p);
                        var forward=i==0?Vector2.right:Vector2.left; var origin=new Vector2(i==0?-65:65,0);
                        p.Motion.ShiftWithSurface(origin-p.Motion.Position); p.Motion.BeginIdleHold();
                        var chunks=(Array)Get(p.Pet.Lizard,"bodyChunks");
                        for(int j=0;j<3;j++) { Set(chunks.GetValue(j),"pos",origin-forward*17*j); Set(chunks.GetValue(j),"lastPos",origin-forward*17*j); Set(chunks.GetValue(j),"vel",Vector2.zero); }
                        for(int j=0;j<80;j++) p.Advance(.025f,false,false);
                    }
                    // Exercise the user's normal toggle path, without the debug scuffle trigger.
                    int gripTicks=0,holdTicks=0,longestHold=0;
                    for(int tick=0;tick<480;tick++)
                    {
                        Call(host,"SimulatePets",.025f);
                        if(pets[0].Motion.Grappling || pets[1].Motion.Grappling)
                        { gripTicks++; holdTicks++; longestHold=Math.Max(longestHold,holdTicks); }
                        else holdTicks=0;
                        foreach(var p in pets) p.Draw();
                        if(tick%10!=0) continue;
                        int frame=tick/10;
                        var center=(pets[0].WorldPosition+pets[1].WorldPosition)*.5f;
                        camera.transform.position=new Vector3(center.x,center.y,-10);
                        camera.Render(); RenderTexture.active=target;
                        sheet.ReadPixels(new Rect(0,0,400,200),frame%6*400,(7-frame/6)*200);
                        Debug.Log("COMBAT_FRAME "+frame+" cyan="+Get(pets[0].Pet.Lizard,"animation")+" white="+Get(pets[1].Pet.Lizard,"animation"));
                    }
                    sheet.Apply(); Directory.CreateDirectory("Builds/Checks"); File.WriteAllBytes("Builds/Checks/combat-movement.png",sheet.EncodeToPNG());
                    Check(gripTicks>=10,"Natural combat capture never sustained a grapple");
                    Debug.Log("COMBAT_GRAPPLE_TICKS "+gripTicks);
                    Debug.Log("COMBAT_LONGEST_CONTINUOUS_HOLD_TICKS "+longestHold);
                    Debug.Log("COMBAT_CAPTURE_PASSED");
                }
                finally
                {
                    RenderTexture.active=previous; camera.targetTexture=null;
                    foreach(var p in pets) p.Dispose(); pets.Clear(); native.Dispose();
                    UnityEngine.Object.DestroyImmediate(sheet); UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(root);
                }
            }
        }
        public static void Run(ReferenceContext context)
        {
            var guaranteed=new BiteTuning(25,0,90,1.4f,1,12,lungeChance:1,doubleLungeDelayChance:0);
            var jaw=new PetBite(7,guaranteed);
            int launched=0;
            for(int tick=0;tick<guaranteed.PreparationTicks+1;tick++)
            {
                jaw.Advance(.025f,true,true,true,false);
                if(jaw.Lunging) { launched=tick; break; }
            }
            Check(launched>0,"Prepared lunge never launched");
            jaw.Advance(.025f,true,true,true,true);
            Check(jaw.Recovering && !jaw.Lunging,"Contact did not finish lunge");
            jaw.Advance(.025f,true,true,true,true);
            Check(jaw.Snapping && jaw.Recovering,"Jaw readiness cancelled the bite animation during lunge recovery");
            for(int tick=0;tick<guaranteed.LungeDelayTicks-2;tick++)
            {
                jaw.Advance(.025f,true,true,true,false);
                Check(!jaw.Threatening && !jaw.Lunging,"Lunge restarted during its separate cooldown");
            }
            var noLunge=new PetBite(7,new BiteTuning(25,0,90,1.4f,1,12,lungeChance:0));
            bool displayed=false;
            for(int tick=0;tick<400;tick++)
            {
                noLunge.Advance(.025f,true,true,true,false);
                displayed|=noLunge.Displaying;
                Check(!noLunge.Threatening && !noLunge.Lunging,"Proximity alone forced a lunge");
            }
            Check(displayed,"Threat display disappeared when lunges were unavailable");
            noLunge.Cancel(); Check(!noLunge.Displaying,"Cancellation leaked threat display");
            var cyan=LizardSpecies.Find("cyan").Biting; var white=LizardSpecies.Find("white").Biting;
            Check(cyan.LungeSpeed>white.LungeSpeed && cyan.PreparationTicks>white.PreparationTicks && cyan.LungeRange>white.LungeRange,"White inherited Cyan lunge mechanics");
            var root=new GameObject("Combat movement regression"); var host=root.AddComponent<DesktopApp>();
            var native=new WindowsDesktop(System.Diagnostics.Process.GetCurrentProcess().Id);
            Set(host,"native",native); Set(host,"settings",new DesktopSettings {allowFighting=true});
            var pets=(List<DesktopPet>)Get(host,"pets");
            try
            {
                var config=new DesktopSettings {id="9320",scale=1,sound=false,roam=false,jumps=false,climbingMode=ClimbingMode.EdgesAndBackgrounds};
                var area=new Rect(-700,-400,1400,800);
                var a=new DesktopPet(context,root.transform,DesktopPetConfiguration.From(config,"a"),area,0); pets.Add(a);
                var b=new DesktopPet(context,root.transform,DesktopPetConfiguration.From(config,"b"),area,1); pets.Add(b);
                var m=a.Motion;
                for(int i=0;i<80;i++) m.Advance(.025f);
                m.RivalTarget=m.Position+Vector2.right*100;
                foreach(string phase in new[]{"Standard","FightingStance","PrepareToLounge","Lounge","Standard"})
                {
                    m.RivalStance=phase=="FightingStance"; m.RivalPreparing=phase=="PrepareToLounge"; m.RivalLunging=phase=="Lounge";
                    Call(m,"UpdateGraphics");
                    Check(Get(a.Pet.Lizard,"animation").ToString()==phase,"Combat graphics stuck in FightingStance: "+phase);
                }
                m.RivalLunging=false;
                Call(host,"ConfigureRival",a,b,true,true);
                Check(!m.Behavior.HoldPosition,"Contact froze a ready pet");
                var health=context.Blank("LizardState"); Set(health,"health",1f); Set(Get(a.Pet.Lizard,"abstractPhysicalObject"),"state",health);
                var otherPosition=b.Motion.Position;
                m.ReceiveCombatHit(0,Vector2.left); a.Bite.ReceiveHit();
                Check(m.CombatStunned && !b.Motion.CombatStunned,"Impact stun leaked across pets");
                m.Behavior.TaskTarget=m.Position+Vector2.right*200;
                var hitPosition=m.Position;
                m.Advance(0); Check(m.CombatStunned && m.Position==hitPosition,"Pause consumed impact stun");
                m.Advance(.025f);
                Check(!m.DiagnosticDriveTarget.HasValue && m.GripCount==0,"Stunned pet kept driving/planting feet");
                Check(m.Position!=hitPosition,"Hit produced no body motion");
                for(int tick=1;tick<PetBite.RivalHitStunTicks;tick++) m.Advance(.025f);
                Check(!m.CombatStunned,"Impact stun did not expire");
                for(int tick=0;tick<80;tick++) m.Advance(.025f);
                Check(m.GripCount>0,"Pet failed to regain footing after impact");
                Check(b.Motion.Position==otherPosition && (float)Get(health,"health")==1 && !(bool)Get(a.Pet.Lizard,"dead"),"Non-injuring impact changed another pet or health");
            }
            finally { foreach(var p in pets) p.Dispose(); pets.Clear(); native.Dispose(); UnityEngine.Object.DestroyImmediate(root); }
            Debug.Log("COMBAT_PHASE_LUNGE_DELAY_IMPACT_CHECK_PASSED");
        }
    }
}
