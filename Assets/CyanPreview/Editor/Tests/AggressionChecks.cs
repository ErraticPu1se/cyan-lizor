using System;
using System.Collections.Generic;
using UnityEngine;
using static CyanPreview.ReferenceContext;
namespace CyanPreview.Editor
{
    public static class AggressionChecks
    {
        static void Check(bool value,string message) { if(!value) throw new Exception(message); }
        static void Pose(DesktopPet pet,Vector2 head,Vector2 forward)
        {
            pet.Motion.ShiftWithSurface(head-pet.Motion.Position); pet.Motion.BeginIdleHold();
            var chunks=(Array)Get(pet.Pet.Lizard,"bodyChunks");
            for(int i=0;i<3;i++)
            {
                var point=head-forward*17*i;
                Set(chunks.GetValue(i),"pos",point); Set(chunks.GetValue(i),"lastPos",point); Set(chunks.GetValue(i),"vel",Vector2.zero);
            }
        }
        public static void Run(ReferenceContext context)
        {
            foreach(float scale in new[]{1f,2f})
            {
                var root=new GameObject("Automatic aggression regression"); var host=root.AddComponent<DesktopApp>();
                var native=new WindowsDesktop(System.Diagnostics.Process.GetCurrentProcess().Id);
                var settings=new DesktopSettings {id="9320",allowFighting=false,sound=false,roam=false,scale=scale,climbingMode=ClimbingMode.EdgesAndBackgrounds};
                Set(host,"native",native); Set(host,"settings",settings);
                var pets=(List<DesktopPet>)Get(host,"pets");
                var area=new Rect(-2000*scale,-500*scale,4000*scale,1000*scale);
                try
                {
                    foreach(string key in new[]{"a","b"})
                    {
                        var config=DesktopPetConfiguration.From(settings,key); config.id="9320";
                        var pet=new DesktopPet(context,root.transform,config,area,pets.Count); pets.Add(pet);
                        for(int i=0;i<80;i++) pet.Advance(.025f,false,false);
                    }
                    var a=pets[0]; var b=pets[1];
                    Pose(a,new Vector2(-400,0),Vector2.right); Pose(b,new Vector2(400,0),Vector2.left);
                    Call(host,"AdvanceScuffles",.025f);
                    Check(!a.Motion.RivalTarget.HasValue && !b.Motion.RivalTarget.HasValue,"Fighting off started aggression");
                    settings.allowFighting=true; Call(host,"SimulatePets",.025f);
                    Check(!a.Motion.RivalTarget.HasValue && !b.Motion.RivalTarget.HasValue,"Sight range bypassed the personality start range");
                    Pose(a,Vector2.zero,Vector2.right); Pose(b,Vector2.right*(PetContacts.PairFightRange(a,b)/scale-.5f),Vector2.left);
                    Call(host,"AdvanceScuffles",.025f);
                    Check(a.Motion.RivalTarget.HasValue && b.Motion.RivalTarget.HasValue,"Entering the personality range did not start fighting");
                    Check(settings.scuffleRequest==0 && Get(host,"manualPair")==null,"Automatic aggression required the debug button");
                    float initial=Vector2.Distance(a.WorldPosition,b.WorldPosition),closest=initial;
                    for(int i=0;i<20;i++)
                    {
                        Call(host,"SimulatePets",.025f);
                        closest=Mathf.Min(closest,Vector2.Distance(a.WorldPosition,b.WorldPosition));
                    }
                    Check(closest<initial-5*scale,"Aggression assigned targets without approaching when roaming was off");
                    Call(b.Motion,"ChangeState",PetMotionState.Airborne); Call(host,"AdvanceScuffles",.025f);
                    Check(a.Motion.RivalTarget.HasValue,"An established rival's flight cancelled pursuit");
                    Call(b.Motion,"ChangeState",PetMotionState.Crawling);

                    var third=new DesktopPet(context,root.transform,DesktopPetConfiguration.From(settings,"c"),area,2);
                    pets.Insert(0,third); Pose(third,a.Motion.Position+Vector2.up*100,Vector2.down);
                    Call(host,"AdvanceScuffles",.025f);
                    Check(!third.Motion.RivalTarget.HasValue && a.Motion.RivalTarget.HasValue && b.Motion.RivalTarget.HasValue,"Earlier roster entry stole an active rival");
                    settings.allowFighting=false; Call(host,"AdvanceScuffles",.025f);
                    foreach(var pet in pets) Check(!pet.Motion.RivalTarget.HasValue && !pet.Motion.Grappling,"Disabling fighting retained pursuit/grip");
                    pets.Remove(third); third.Dispose();
                    var fights=(Dictionary<string,PetScuffle>)Get(host,"scuffles"); fights.Clear();
                    Pose(a,new Vector2(-900,0),Vector2.right); Pose(b,new Vector2(900,0),Vector2.left);
                    settings.allowFighting=true; Call(host,"AdvanceScuffles",.025f);
                    Check(!a.Motion.RivalTarget.HasValue && !b.Motion.RivalTarget.HasValue,"Aggression acquired a pet beyond sight range");
                }
                finally
                {
                    Call(host,"ClearGrapples"); foreach(var pet in pets) pet.Dispose(); pets.Clear();
                    native.Dispose(); UnityEngine.Object.DestroyImmediate(root);
                }
            }
            var cooling=new PetScuffle(); cooling.TryStartManual(); cooling.Interrupt();
            for(int i=0;i<70;i++) cooling.Advance(.1f,true,true,240,false,0,0,false,250,300);
            Check(!cooling.Active,"Automatic aggression bypassed encounter cooldown");
            for(int i=0;i<20;i++) cooling.Advance(.1f,true,true,240,false,0,0,false,250,300);
            Check(cooling.WaitingForSeparation && !cooling.TryStartManual(),"Nearby rivals restarted without separating");
            cooling.Advance(.025f,true,true,310,false,0,0,false,250,300);
            cooling.Advance(.025f,true,true,240,false,0,0,false,250,300);
            Check(cooling.Active,"Separated rivals could not start a fresh encounter");
            Debug.Log("AUTOMATIC_AGGRESSION_TOGGLE_APPROACH_SCALE_FLIGHT_PAIR_COOLDOWN_CHECK_PASSED");
        }
    }
}
