using System;
using System.Collections.Generic;
using UnityEngine;
using static CyanPreview.ReferenceContext;
namespace CyanPreview.Editor
{
    public static class GrappleEscapeChecks
    {
        sealed class FixedRoll : System.Random
        {
            readonly double value;
            public int Calls;
            public FixedRoll(double value) { this.value=value; }
            public override double NextDouble() { Calls++; return value; }
        }
        static void Check(bool value,string message) { if(!value) throw new Exception(message); }
        public static void Run(ReferenceContext context)
        {
            var root=new GameObject("Captive escape regression"); var host=root.AddComponent<DesktopApp>();
            var native=new WindowsDesktop(System.Diagnostics.Process.GetCurrentProcess().Id);
            var settings=new DesktopSettings {id="9320",allowFighting=true,sound=false,roam=false,scale=1,climbingMode=ClimbingMode.EdgesAndBackgrounds};
            Set(host,"native",native); Set(host,"settings",settings);
            var pets=(List<DesktopPet>)Get(host,"pets");
            try
            {
                foreach(string key in new[]{"a","b"}) pets.Add(new DesktopPet(context,root.transform,DesktopPetConfiguration.From(settings,key),new Rect(-700,-400,1400,800),pets.Count));
                var a=pets[0]; var b=pets[1];
                var grip=new PetGrapple(a,b,0,17); var success=new FixedRoll(0); Set(grip,"escapeRandom",success);
                b.Bite.EscapeSnap();
                Check(grip.EscapeAttemptTicks>=32 && grip.EscapeAttemptTicks<=48,"Escape response outside desktop pacing range");
                for(int i=0;i<grip.EscapeAttemptTicks-1;i++) Check(!grip.Prepare(),"Captive escaped before its response opportunity");
                Check(grip.Prepare() && grip.EscapeAttempted && success.Calls==1,"Ready captive failed its one-shot escape bite");
                for(int i=0;i<100;i++) Check(!grip.Prepare(),"Escape attempt repeated within one continuous grab");
                Check(success.Calls==1,"Failed to consume escape opportunity"); grip.Release();

                grip=new PetGrapple(a,b,0,18); var failure=new FixedRoll(1); Set(grip,"escapeRandom",failure);
                for(int i=0;i<210;i++) Check(!grip.Prepare(),"Failed escape roll released the captive");
                Check(grip.EscapeAttempted && failure.Calls==1,"Failed escape roll was retried");
                Check(a.Motion.HoldingRival && b.Motion.HeldByRival,"Failed escape ended the hold");
                var chunksA=(Array)Get(a.Pet.Lizard,"bodyChunks"); var chunksB=(Array)Get(b.Pet.Lizard,"bodyChunks");
                Set(chunksA.GetValue(1),"vel",Vector2.zero); Set(chunksB.GetValue(1),"vel",Vector2.zero);
                for(int i=0;i<4;i++) grip.Prepare();
                Check(a.Motion.BodyVelocity(1).sqrMagnitude>.01f && b.Motion.BodyVelocity(1).sqrMagnitude>.01f,"Long hold lost the holder swing or captive struggle");
                Call(a.Motion,"UpdateGraphics"); Check(Get(a.Pet.Lizard,"animation").ToString()=="ShakePrey","Long hold lost its shaking animation");
                Check(Mathf.Abs(grip.EscapeChance-.72f)<.001f,"Cyan escape chance did not use breed value");
                a.Config.scale=Mathf.Sqrt(3); Check(Mathf.Abs(grip.EscapeChance-.072f)<.001f,"Heavier holder did not reduce escape chance"); a.Config.scale=1;
                Check(Mathf.Abs(LizardSpecies.Find("white").Grappling.EscapeBiteChance-.7f)<.001f,"White inherited Cyan escape chance"); grip.Release();

                // A quiet, correctly attached grip can last longer, but is never locked in.
                foreach(var chunk in chunksA) Set(chunk,"vel",Vector2.zero);
                foreach(var chunk in chunksB) Set(chunk,"vel",Vector2.zero);
                b.Motion.ShiftWithSurface(a.Motion.BitePoint-b.Motion.Position);
                grip=new PetGrapple(a,b,0,20); Set(grip,"random",new FixedRoll(.02));
                Check(grip.Solve(),"Old spontaneous release rate still cuts short a stable hold");
                Set(grip,"random",new FixedRoll(.001));
                Check(!grip.Solve(),"Stable hold cannot release spontaneously"); grip.Release();

                Set(b,"Bite",new PetBite(9,new BiteTuning(25,0,90,1.4f,1,100))); b.Bite.EscapeSnap();
                grip=new PetGrapple(a,b,0,19); var notReady=new FixedRoll(0); Set(grip,"escapeRandom",notReady);
                for(int i=0;i<160;i++) Check(!grip.Prepare(),"Unready captive retried escape after its opportunity passed");
                Check(grip.EscapeAttempted && notReady.Calls==0 && b.Bite.JawReadyForBite,"Jaw readiness did not gate the one-shot attempt"); grip.Release();

                Set(b,"Bite",new PetBite(10,b.Pet.Species.Biting));
                b.Motion.ShiftWithSurface(a.Motion.BitePoint-b.Motion.Position);
                Check((bool)Call(host,"TryStartGrapple",a,b,0),"Host could not start escape fixture");
                grip=((List<PetGrapple>)Get(host,"grapples"))[0]; Set(grip,"escapeRandom",new FixedRoll(0));
                Call(host,"AdvanceContactBites",.025f,new HashSet<string>());
                Check(a.Bite.Jaw==0 && b.Bite.Jaw==0,"Incidental bite path bypassed an active grip");
                var healthA=context.Blank("LizardState"); var healthB=context.Blank("LizardState");
                Set(healthA,"health",1f); Set(healthB,"health",1f);
                Set(Get(a.Pet.Lizard,"abstractPhysicalObject"),"state",healthA); Set(Get(b.Pet.Lizard,"abstractPhysicalObject"),"state",healthB);
                Call(host,"ApplyBite",b,a,BiteDecision.Hit,0);
                Check(a.Motion.HoldingRival && !a.Motion.CombatStunned,"Captive used an ordinary attack while held");
                Call(a.Motion,"ChangeState",PetMotionState.Charging); Call(b.Motion,"ChangeState",PetMotionState.Charging);
                a.Motion.Advance(.025f); b.Motion.Advance(.025f);
                Check(a.Motion.State!=PetMotionState.Charging && b.Motion.State!=PetMotionState.Charging,"Active grip retained jump charge forces");
                settings.paused=true;
                for(int i=0;i<30;i++) Call(host,"PrepareGrapples");
                Check(!grip.EscapeAttempted && b.Bite.Jaw==0,"Pause advanced captive response"); settings.paused=false;
                for(int i=0;i<grip.EscapeAttemptTicks-1;i++) { Call(host,"AdvanceScuffles",.025f); Call(host,"PrepareGrapples"); Check(a.Motion.HoldingRival,"Host released before escape response"); }
                Call(host,"AdvanceScuffles",.025f); Call(host,"PrepareGrapples");
                Check(!a.Motion.Grappling && !b.Motion.Grappling && a.Motion.CombatStunned && b.Bite.Snapping,"Escape bite did not release and recoil the holder");
                Check((float)Get(healthA,"health")==1 && (float)Get(healthB,"health")==1 && !(bool)Get(a.Pet.Lizard,"dead") && !(bool)Get(b.Pet.Lizard,"dead"),"Escape bite injured a pet");
                for(int i=0;i<80;i++) { a.Motion.Advance(.025f); b.Motion.Advance(.025f); }
                Check(a.Motion.GripCount>0 && b.Motion.GripCount>0,"Escape prevented footing recovery");
                Check((bool)Call(host,"TryStartGrapple",a,b,0),"New grab did not restart after recovery");
                a.Motion.ReceiveCombatHit(0,Vector2.left); Call(host,"ValidateGrapples");
                Check(!a.Motion.HoldingRival && !b.Motion.HeldByRival,"Stunned holder retained its captive");
                Debug.Log("CAPTIVE_ESCAPE_ONE_SHOT_READY_MASS_PAUSE_NO_DAMAGE_LIVELY_HOLD_CHECK_PASSED");
            }
            finally
            {
                Call(host,"ClearGrapples"); foreach(var p in pets) p.Dispose(); pets.Clear();
                native.Dispose(); UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
