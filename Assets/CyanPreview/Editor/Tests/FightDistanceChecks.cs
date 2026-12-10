using System;
using System.Collections.Generic;
using UnityEngine;
using static CyanPreview.ReferenceContext;
namespace CyanPreview.Editor
{
    public static class FightDistanceChecks
    {
        static void Check(bool value,string message) { if(!value) throw new Exception(message); }
        public static void Verify() { using(var c=new ReferenceContext(System.IO.Path.GetFullPath("local-data"))) Run(c); }
        static void Tick(PetScuffle fight,float distance,float dt=.025f,bool carrier=false)
            => fight.Advance(dt,true,true,distance,false,0,0,carrier,250,300);
        static void Pose(DesktopPet pet,Vector2 position,Vector2 forward)
        {
            pet.Motion.ShiftWithSurface(position-pet.Motion.Position); pet.Motion.BeginIdleHold();
            var chunks=(Array)Get(pet.Pet.Lizard,"bodyChunks");
            for(int i=0;i<3;i++)
            {
                var p=position-forward*17*i;
                Set(chunks.GetValue(i),"pos",p); Set(chunks.GetValue(i),"lastPos",p); Set(chunks.GetValue(i),"vel",Vector2.zero);
            }
        }
        public static void Run(ReferenceContext context)
        {
            Check(PetConflictResponse.StartBodyLengths(0,0)==3 && PetConflictResponse.StartBodyLengths(.5f,.5f)==5
                && PetConflictResponse.StartBodyLengths(1,1)==7,"Personality fight range lost its 3/5/7 body-length bounds");
            Check(PetConflictResponse.StartBodyLengths(1,0)>PetConflictResponse.StartBodyLengths(0,1),"Bravery outweighed aggression");
            Check(PetConflictResponse.StartBodyLengths(float.NaN,float.PositiveInfinity)==5,"Invalid personality did not use neutral range");
            foreach(float dt in new[]{.0125f,.025f,.1f})
            {
                var fight=new PetScuffle(); Tick(fight,251,dt); Check(!fight.Active,"Fight started outside radius");
                Tick(fight,250,dt); Check(fight.Active,"Fight did not start at radius");
                Tick(fight,270,dt); Check(fight.Active,"Crossing start radius instantly cancelled fight");
                fight.Interrupt();
                Tick(fight,301,0); Tick(fight,301,float.NaN);
                Check(fight.NeedsSeparation,"Paused/invalid time cleared separation requirement");
                for(int i=0;i<Mathf.CeilToInt(9/dt);i++) Tick(fight,200,dt,true);
                Check(fight.WaitingForSeparation && !fight.TryStartManual(),"Cooldown, food or manual start bypassed separation");
                Tick(fight,301,dt); Tick(fight,200,dt);
                Check(fight.Active,"Separated pair could not restart after cooldown");
                fight.Interrupt(); Tick(fight,301,dt);
                for(int i=0;i<Mathf.FloorToInt(7/dt);i++) Tick(fight,200,dt);
                Check(!fight.Active,"Early separation bypassed eight-second rest");
            }
            // A wall behind the loser must produce a side route, not an unreachable off-screen point.
            var surface=new BackgroundSurfaces(new Rect(-500,-500,1000,1000));
            var route=new PetConflictResponse(0,1);
            var destination=route.RetreatTarget(new Vector2(475,0),new Vector2(450,0),300,50,surface);
            Check(Vector2.Distance(destination,new Vector2(450,0))>=300 && Mathf.Abs(destination.y)>100,"Boundary retreat did not choose a way around");
            for(int i=0;i<41;i++) route.Advance(.025f);
            var alternate=route.RetreatTarget(new Vector2(475,0),new Vector2(450,0),300,50,surface);
            Check(Vector2.Distance(alternate,destination)>25,"Stalled retreat reused the same destination");

            var root=new GameObject("Fight distance and escape regression"); var host=root.AddComponent<DesktopApp>();
            var native=new WindowsDesktop(System.Diagnostics.Process.GetCurrentProcess().Id);
            var settings=new DesktopSettings {allowFighting=true}; Set(host,"native",native); Set(host,"settings",settings);
            var pets=(List<DesktopPet>)Get(host,"pets"); var fights=(Dictionary<string,PetScuffle>)Get(host,"scuffles");
            try
            {
                foreach(string key in new[]{"a","b"})
                {
                    var config=DesktopPetConfiguration.From(new DesktopSettings {id="9320",sound=false,roam=false,scale=1,climbingMode=ClimbingMode.EdgesAndBackgrounds},key);
                    var pet=new DesktopPet(context,root.transform,config,new Rect(-1000,-600,2000,1200),pets.Count); pets.Add(pet);
                    for(int i=0;i<80;i++) pet.Advance(.025f,false,false);
                }
                var a=pets[0]; var b=pets[1];
                float normal=PetContacts.FightRange(a); a.Config.scale=2;
                Check(Mathf.Abs(PetContacts.FightRange(a)-normal*2)<.001f,"Display scale did not scale fight radius");
                Check(PetContacts.PairFightRange(a,b)==PetContacts.FightRange(a),"Larger initiator's radius was averaged away"); a.Config.scale=1;
                Pose(a,Vector2.zero,Vector2.left); Pose(b,Vector2.right*60,Vector2.left);
                var encounter=new PetScuffle(); encounter.TryStartManual(); fights.Add("a|b",encounter);
                Set(a,"Conflict",new PetConflictResponse(0,1)); Set(b,"Conflict",new PetConflictResponse(1,0));
                a.Conflict.NoticeHit(1); a.Conflict.NoticeHit(1); Call(host,"AdvanceScuffles",.025f);
                Check(a.Conflict.Retreating && b.Motion.Behavior.HoldPosition,"Yield failed to stop the winner pursuing");
                Check(Vector2.Distance(a.Conflict.Destination.Value*a.Config.scale,b.WorldPosition)>=PetContacts.EscapeRange(a,b),"Escape target remained in either rival's start radius");
                settings.paused=true; var before=a.WorldPosition;
                for(int i=0;i<40;i++) Call(host,"SimulatePets",.1f);
                Check(a.Conflict.Retreating && a.WorldPosition==before,"Pause advanced retreat"); settings.paused=false;
                float farthest=Vector2.Distance(a.WorldPosition,b.WorldPosition);
                for(int i=0;i<420 && encounter.Active;i++)
                {
                    Call(host,"SimulatePets",.025f);
                    farthest=Mathf.Max(farthest,Vector2.Distance(a.WorldPosition,b.WorldPosition));
                    Check(!a.Bite.Lunging && !b.Bite.Lunging && !a.Motion.Grappling && !b.Motion.Grappling,"Yielding pair resumed attacks");
                }
                Debug.Log("RETREAT_DISTANCE actual="+farthest+" required="+PetContacts.EscapeRange(a,b));
                Check(farthest>=PetContacts.EscapeRange(a,b) && !encounter.Active,"Grounded loser failed to leave fight range before timeout");

                // A blocked retreat may time out, but proximity cannot restart it or allow incidental bites.
                fights.Clear(); encounter=new PetScuffle(); encounter.TryStartManual(); fights.Add("a|b",encounter);
                Pose(a,Vector2.zero,Vector2.right); Pose(b,Vector2.right*35,Vector2.left);
                Set(a,"Conflict",new PetConflictResponse(0,1)); Set(b,"Conflict",new PetConflictResponse(1,0));
                a.Conflict.NoticeHit(1); a.Conflict.NoticeHit(1);
                a.Conflict.ObserveThreat(.025f,1,false,true);
                for(int i=0;i<800;i++) Call(host,"AdvanceScuffles",.025f);
                Check(encounter.WaitingForSeparation && !a.Conflict.Retreating,"Blocked retreat failed to finish with separation protection");
                Check(!a.Motion.RivalTarget.HasValue && !b.Motion.RivalTarget.HasValue && a.Bite.Jaw==0 && b.Bite.Jaw==0,"Cooling pair kept attacking at contact");
                Check(!(bool)Get(a.Pet.Lizard,"dead") && !(bool)Get(b.Pet.Lizard,"dead"),"Escape killed a pet");
            }
            finally { Call(host,"ClearGrapples"); foreach(var pet in pets) pet.Dispose(); pets.Clear(); native.Dispose(); UnityEngine.Object.DestroyImmediate(root); }
            Debug.Log("FIGHT_PERSONALITY_DISTANCE_ESCAPE_TIMEOUT_SEPARATION_CHECK_PASSED");
        }
    }
}
