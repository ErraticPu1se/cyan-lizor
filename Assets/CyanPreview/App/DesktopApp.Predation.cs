using System.Collections.Generic;
using UnityEngine;
namespace CyanPreview
{
    public sealed partial class DesktopApp
    {
        readonly List<PetPredation> predations=new List<PetPredation>();
        readonly System.Random huntingRandom=new System.Random(19471);
        void ChooseHunt(PetScuffle fight,DesktopPet a,DesktopPet b)
        {
            if(a.PredationCooldown>0 || b.PredationCooldown>0 || a.Feeding.Active || b.Feeding.Active
                || food.Owner!=FoodOwner.None || GripFor(a)!=null || GripFor(b)!=null) return;
            float first=PetPredation.Interest(a,b),second=PetPredation.Interest(b,a);
            if(first+second<=0) return;
            // One weighted choice per encounter. 0.15 is a relationship weight, not a per-tick probability.
            double choice=huntingRandom.NextDouble()*(first+second+.35f);
            if(choice<first) fight.HunterKey=a.Config.key;
            else if(choice<first+second) fight.HunterKey=b.Config.key;
        }
        void AdvanceHunt(PetScuffle fight,DesktopPet hunter,DesktopPet prey,float dt)
        {
            ObserveSpeciesFear(prey,hunter,dt,true);
            if(hunter.Conflict.HasYielded || (prey.Conflict.HasYielded && !prey.Conflict.Retreating)
                || (!prey.Conflict.Retreating && Vector2.Distance(hunter.WorldPosition,prey.WorldPosition)>=PetContacts.EscapeRange(hunter,prey)))
            { hunter.Bite.Cancel(); prey.Bite.Cancel(); fight.Interrupt(); return; }
            prey.Bite.Cancel(); if(prey.Conflict.Retreating) ConfigureRetreat(prey,hunter); else ConfigureCaution(prey,hunter);
            var target=PetContacts.TargetPoint(hunter,prey);
            hunter.Motion.RivalTarget=hunter.Local(target);
            int contact=PetContacts.BiteContact(hunter,prey,out bool near);
            near=Vector2.Distance(hunter.WorldPosition,target)<hunter.Bite.EngagementRange*hunter.Config.scale;
            var decision=hunter.Bite.Advance(dt,true,!hunter.Motion.CombatStunned,near,contact>=0,
                hunter.Motion.FacingRival(hunter.Local(target)),hunter.Motion.State==PetMotionState.Crawling && hunter.Motion.GripCount>0,
                Vector2.Distance(hunter.WorldPosition,target)<=hunter.Pet.Species.Biting.AttemptRadius*hunter.Config.scale,
                Vector2.Distance(hunter.WorldPosition,prey.WorldPosition)/hunter.Config.scale);
            if(decision==BiteDecision.Hit && contact>=0 && hunter.Motion.BiteToward(hunter.Local(target))
                && TryCapturePrey(hunter,prey,contact))
            { hunter.Audio?.Bite(true); fight.Interrupt(); return; }
            ApplyBite(hunter,prey,decision==BiteDecision.Hit?BiteDecision.None:decision,contact);
            ConfigureRival(hunter,prey,near,contact>=0);
            // Hunting uses pursuit locomotion, not the stationary rival threat display.
            var m=hunter.Motion; m.RivalPursuingCarrier=true; m.RivalStance=false;
            m.Behavior.HoldPosition=m.CombatStunned || m.RivalPreparing || m.RivalLunging || m.RivalRecovering;
            m.Behavior.TaskRunSpeed=.8f; m.AutonomousJumps=hunter.Pet.Species.Movement.CanPropel && !m.Behavior.HoldPosition;
        }
        bool TryCapturePrey(DesktopPet hunter,DesktopPet prey,int chunk)
        {
            if(hunter.Pet.Species.PreyInterestIn(prey.Pet.Species.Id)<=0 || hunter.PredationCooldown>0 || prey.PredationCooldown>0
                || hunter.Feeding.Active || prey.Feeding.Active || food.Owner!=FoodOwner.None || !TryStartGrapple(hunter,prey,chunk)) return false;
            var grip=GripFor(hunter); var capture=new PetPredation(hunter,prey,grip);
            float length=Mathf.Max(hunter.Motion.HeadToTailLength,prey.Motion.HeadToTailLength*prey.Config.scale/hunter.Config.scale);
            if(!capture.Route.BeginCarrying(hunter.Motion.Position,hunter.Surfaces.Bounds,length)) { ReleaseGrip(grip); return false; }
            ResetPredationPose(hunter); ResetPredationPose(prey);
            grip.PreyCarry=true; hunter.Motion.CarryingPrey=true;
            hunter.PredationBusy=prey.PredationBusy=true;
            predations.Add(capture); return true;
        }
        static void ResetPredationPose(DesktopPet pet)
        {
            pet.Bite.Cancel(); pet.Conflict.Cancel(); pet.Tongue?.Cancel(); pet.PendingTongueClick=pet.AfterFlickTarget=null;
            var m=pet.Motion;
            m.TongueActive=false; m.TongueLookTarget=null; m.RivalTarget=null; m.RivalJaw=0;
            m.RivalStance=m.RivalPreparing=m.RivalLunging=m.RivalPropelling=m.RivalRecovering=m.RivalBiting=m.RivalPursuingCarrier=m.ContactJaw=false;
            m.Behavior.TaskTarget=null; m.Behavior.TaskRunSpeed=null; m.Behavior.HoldPosition=false; m.AutonomousJumps=false;
        }
        void AdvancePredations(float dt)
        {
            if(settings.paused || dt<=0) return;
            foreach(var p in pets) p.PredationCooldown=Mathf.Max(0,p.PredationCooldown-dt);
            if(!settings.allowFighting) { CancelPredations(); return; }
            for(int i=predations.Count-1;i>=0;i--)
            {
                var capture=predations[i]; var h=capture.Hunter; var p=capture.Prey; var route=capture.Route;
                if(!pets.Contains(h) || !pets.Contains(p) || h.Motion!=capture.HunterMotion || p.Motion!=capture.PreyMotion
                    || (!capture.Consumed && !grapples.Contains(capture.Grip)))
                { CancelPredation(capture); predations.RemoveAt(i); continue; }
                if(capture.RespawnTicks>0 && --capture.RespawnTicks==0) RestorePrey(p,true);
                if(!capture.HunterReturned)
                {
                    var previous=route.Stage;
                    var occupied=h.Motion.OccupiedBounds;
                    if(!capture.Consumed)
                    {
                        var other=p.Motion.OccupiedBounds; float scale=p.Config.scale/h.Config.scale;
                        occupied=Rect.MinMaxRect(Mathf.Min(occupied.xMin,other.xMin*scale),Mathf.Min(occupied.yMin,other.yMin*scale),
                            Mathf.Max(occupied.xMax,other.xMax*scale),Mathf.Max(occupied.yMax,other.yMax*scale));
                    }
                    route.Advance(dt,h.Motion.Position,h.Motion.MouthPosition,h.Input.CapturesPointer,h.Surfaces.Bounds,
                        h.Motion.State==PetMotionState.Crawling,occupied);
                    if(previous==FeedingStage.Eating && route.Stage==FeedingStage.Emerging)
                    {
                        ReleaseGrip(capture.Grip); capture.RespawnTicks=400;
                        p.PredationFrozen=false; p.SetRespawnHidden(true);
                    }
                    else if(!capture.Consumed && (route.Stage==FeedingStage.Emerging || !route.Active))
                    { CancelPredation(capture); predations.RemoveAt(i); continue; }
                    h.PredationFrozen=route.Frozen;
                    if(!capture.Consumed) p.PredationFrozen=route.Frozen;
                    if(route.UsingRoute && !h.Den.Active)
                    {
                        h.Den.Open(route.DenDistance);
                        if(!capture.Consumed) p.Den.Open(route.DenDistance*h.Config.scale/p.Config.scale);
                    }
                    h.Motion.Behavior.TaskTarget=route.UsingRoute?(route.Stage==FeedingStage.Emerging?route.ReturnPoint:route.Den):route.Target;
                    h.Motion.Behavior.HoldPosition=route.Frozen;
                    h.Motion.Behavior.TaskRunSpeed=.8f; h.Motion.AutonomousJumps=false;
                    if(h.Motion.Behavior.TaskTarget.HasValue) h.Motion.LookAt(h.Motion.Behavior.TaskTarget);
                    if(!route.Active)
                    {
                        h.Den.Close(); h.Motion.ReleaseSupport(); h.PredationBusy=h.PredationFrozen=false;
                        h.PredationCooldown=8; ResetPredationPose(h); capture.HunterReturned=true;
                    }
                }
                if(capture.Complete) predations.RemoveAt(i);
            }
        }
        static void RestorePrey(DesktopPet pet,bool fromTop)
        {
            pet.Den.Close(); pet.PredationBusy=pet.PredationFrozen=false; pet.PredationCooldown=8;
            ResetPredationPose(pet); pet.SetRespawnHidden(false);
            var area=pet.Surfaces.Bounds;
            var point=new Vector2(Mathf.Clamp(pet.Motion.Position.x,area.xMin+60,area.xMax-60),
                fromTop?area.yMax-30:Mathf.Clamp(pet.Motion.Position.y,area.yMin+30,area.yMax-30));
            pet.Motion.RespawnFalling(point);
        }
        void CancelPredation(PetPredation capture)
        {
            if(grapples.Contains(capture.Grip)) ReleaseGrip(capture.Grip);
            if(pets.Contains(capture.Hunter) && capture.Hunter.Motion==capture.HunterMotion && !capture.HunterReturned) RestorePrey(capture.Hunter,false);
            if(capture.RespawnTicks!=0 && pets.Contains(capture.Prey) && capture.Prey.Motion==capture.PreyMotion
                && (capture.Prey.PredationBusy || capture.Prey.HiddenForRespawn)) RestorePrey(capture.Prey,false);
        }
        void CancelPredations()
        { foreach(var capture in predations) CancelPredation(capture); predations.Clear(); }
    }
}
