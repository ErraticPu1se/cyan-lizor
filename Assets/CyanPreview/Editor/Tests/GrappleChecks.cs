using System;
using System.Collections.Generic;
using UnityEngine;
using static CyanPreview.ReferenceContext;
namespace CyanPreview.Editor
{
    public static class GrappleChecks
    {
        static void Check(bool value,string message) { if(!value) throw new Exception(message); }
        static void Pose(DesktopPet p,Vector2 head,Vector2 forward)
        {
            p.Motion.ShiftWithSurface(head/p.Config.scale-p.Motion.Position);
            var chunks=(Array)Get(p.Pet.Lizard,"bodyChunks");
            for(int i=0;i<3;i++)
            {
                var point=head/p.Config.scale-forward*17*i;
                Set(chunks.GetValue(i),"pos",point); Set(chunks.GetValue(i),"lastPos",point); Set(chunks.GetValue(i),"vel",Vector2.zero);
            }
        }
        public static void Run(ReferenceContext context)
        {
            var root=new GameObject("Grapple regression"); var host=root.AddComponent<DesktopApp>();
            var native=new WindowsDesktop(System.Diagnostics.Process.GetCurrentProcess().Id);
            var settings=new DesktopSettings {allowFighting=true,sound=false,roam=false,scale=1,climbingMode=ClimbingMode.EdgesAndBackgrounds};
            Set(host,"native",native); Set(host,"settings",settings);
            var pets=(List<DesktopPet>)Get(host,"pets");
            try
            {
                for(int i=0;i<2;i++)
                {
                    var config=DesktopPetConfiguration.From(settings,i==0?"grip-a":"grip-b");
                    config.id=i==0?"9320":"12345"; config.species=i==0?"cyan":"white";
                    pets.Add(new DesktopPet(context,root.transform,config,new Rect(-500,-300,1000,600),i));
                }
                var a=pets[0]; var b=pets[1];
                Pose(a,Vector2.zero,Vector2.right); Pose(b,new Vector2(25,0),Vector2.up);
                var health=context.Blank("LizardState"); Set(health,"health",1f); Set(Get(b.Pet.Lizard,"abstractPhysicalObject"),"state",health);
                var chunks=(Array)Get(a.Pet.Lizard,"bodyChunks"); var rotation=Get(chunks.GetValue(0),"rotationChunk");
                var grip=new PetGrapple(a,b,0,19); var initial=b.Motion.BodyPosition(2);
                float maxGap=0,maxExcursion=0,lateExcursion=0; var lateStart=initial;
                for(int tick=0;tick<160;tick++)
                {
                    grip.Prepare(); a.Advance(.025f,false,false); b.Advance(.025f,false,false);
                    PetContacts.Resolve(a,b,.025f);
                    Check(grip.Solve(false),"Grip escaped without stretch or high relative momentum");
                    maxGap=Mathf.Max(maxGap,Vector2.Distance(a.Motion.BitePoint,b.Motion.BodyPosition(0)));
                    maxExcursion=Mathf.Max(maxExcursion,Vector2.Distance(initial,b.Motion.BodyPosition(2)));
                    if(tick==80) lateStart=b.Motion.BodyPosition(2);
                    if(tick>80) lateExcursion=Mathf.Max(lateExcursion,Vector2.Distance(lateStart,b.Motion.BodyPosition(2)));
                }
                Check(maxGap<24,"Mouth attachment failed to hold the contacted chunk");
                Check(maxExcursion>6,"Caught body did not struggle around mouth attachment");
                Check(lateExcursion>6,"Long hold settled instead of continuing to swing");
                Check(a.Motion.GripCount==0 && b.Motion.GripCount==0,"Grapple remained pinned to all footholds");
                Check(ReferenceEquals(rotation,Get(chunks.GetValue(0),"rotationChunk")),"Cross-pet grip overwrote original orientation connection");
                Check((float)Get(health,"health")==1 && !(bool)Get(b.Pet.Lizard,"dead"),"Grapple changed health or killed pet");
                b.Motion.ShiftWithSurface(Vector2.right*200); Check(!grip.Solve(false),"Stretched grip did not break"); grip.Release();
                for(int i=0;i<80;i++) { a.Advance(.025f,false,false); b.Advance(.025f,false,false); }
                Check(a.Motion.GripCount>0 && b.Motion.GripCount>0,"Released pets failed to regain footing");

                Pose(a,Vector2.zero,Vector2.right); Pose(b,new Vector2(25,0),Vector2.up);
                Check((bool)Call(host,"TryStartGrapple",a,b,0),"Compatible contacting pair could not grab");
                Check(!(bool)Call(host,"TryStartGrapple",b,a,0),"Second grip overconstrained the same pair");
                settings.paused=true; Call(host,"AdvanceScuffles",0f); Check(a.Motion.HoldingRival,"Pause released the grip"); settings.paused=false;
                b.Motion.BeginGrab(b.Motion.Position); Call(host,"ValidateGrapples"); Check(!a.Motion.Grappling && !b.Motion.Grappling,"Cursor pickup retained a cross-pet grip");
                b.Motion.EndGrab();

                // Unequal display scales use world units, preserving the lighter body's share.
                b.Config.scale=.75f; Pose(a,Vector2.zero,Vector2.right); Pose(b,new Vector2(30,0),Vector2.up);
                grip=new PetGrapple(a,b,0,3);
                Check(grip.Solve(false),"Unequal-scale grip failed");
                Check(Vector2.Distance(a.Motion.BitePoint*a.Config.scale,b.WorldPosition)<5,"Unequal-scale grip pulled to the wrong coordinate space");
                b.Config.scale=1;

                settings.allowFighting=false;
                Set(a,"Bite",new PetBite(1,new BiteTuning(25,0,90,1.4f,1,12)));
                bool snapped=false;
                for(int i=0;i<40;i++)
                {
                    Pose(a,Vector2.zero,Vector2.right); Pose(b,new Vector2(25,0),Vector2.up);
                    Call(host,"AdvanceScuffles",.025f); snapped|=a.Bite.Snapping;
                    Check(!a.Motion.RivalTarget.HasValue && !a.Motion.Behavior.TaskTarget.HasValue && !a.Bite.Lunging,"Incidental contact enabled pursuit/lunge");
                }
                Check(snapped,"Turning fighting off disabled ordinary contact bites");
                Check(!(bool)Call(host,"TryStartGrapple",a,b,0),"Fighting off allowed an aggressive grapple");
                settings.allowFighting=true;
                Check((bool)Call(host,"TryStartGrapple",a,b,0),"Grip did not restart");
                pets.Remove(b); Call(host,"ValidateGrapples"); Check(!a.Motion.Grappling,"Removed pet left the other pet attached"); pets.Add(b);
                Check((bool)Call(host,"TryStartGrapple",a,b,0),"Grip restart after removal failed");
                b.Rebuild(b.Config,new Rect(-500,-300,1000,600),b.WorldPosition);
                Call(host,"ValidateGrapples"); Check(!a.Motion.Grappling,"Rebuilt pet left a stale motion reference attached");
                Debug.Log("GRAPPLE_HOLD_STRUGGLE_ESCAPE_SCALE_LIFECYCLE_CONTACT_BITE_CHECK_PASSED");
            }
            finally
            {
                Call(host,"ClearGrapples"); foreach(var p in pets) p.Dispose(); pets.Clear();
                native.Dispose(); UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
