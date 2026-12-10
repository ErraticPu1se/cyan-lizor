using System;
using UnityEngine;
namespace CyanPreview
{
    public enum BiteDecision { None, Home, Hit, Miss }
    public sealed class BiteTuning
    {
        public readonly float Forward, RadiusBonus, AttemptRadius, Homing, Chance;
        public readonly int DelayTicks;
        public readonly float LungeRange, LungeSpeed, CrouchMovement, LungeChance, DoubleLungeDelayChance;
        public readonly int PreparationTicks, LungeDelayTicks;
        public readonly int LungeTicks=20, PropulsionTicks, RecoveryTicks;
        public BiteTuning(float forward,float radiusBonus,float attemptRadius,float homing,float chance,int delayTicks,
            float lungeRange=130,float lungeSpeed=4.5f,int preparationTicks=35,float crouchMovement=-.3f,
            float lungeChance=1f/30,int lungeDelayTicks=110,float doubleLungeDelayChance=.8f,int propulsionTicks=10,int recoveryTicks=40)
        {
            Forward=forward; RadiusBonus=radiusBonus; AttemptRadius=attemptRadius; Homing=homing; Chance=chance; DelayTicks=delayTicks;
            LungeRange=lungeRange; LungeSpeed=lungeSpeed; PreparationTicks=preparationTicks; CrouchMovement=crouchMovement;
            LungeChance=lungeChance; LungeDelayTicks=lungeDelayTicks; DoubleLungeDelayChance=doubleLungeDelayChance;
            PropulsionTicks=propulsionTicks; RecoveryTicks=recoveryTicks;
        }
    }
    // One jaw and random stream per runtime pet, on the same 40 Hz clock as locomotion.
    public sealed class PetBite
    {
        readonly System.Random random;
        readonly BiteTuning tuning;
        float clock;
        int delay, snap, recovery, preparation, lunge, closeAttempts, lungeDelay, stance;
        readonly float aggression;
        public float Jaw { get; private set; }
        public int HomingTicks { get; private set; }
        public int CooldownTicks => delay;
        public bool JawReadyForBite => Jaw>.9f && delay==0;
        public bool Snapping => snap>0;
        public bool Recovering => recovery>0;
        public bool Threatening => preparation>0;
        public bool Displaying => stance>0;
        // A crouching pet may pull back without repeatedly cancelling at the range boundary.
        public float EngagementRange => (tuning?.LungeRange??0)*(Threatening?1.35f:1);
        public bool Lunging => lunge>0;
        public bool Propelling => tuning!=null && lunge>tuning.LungeTicks-tuning.PropulsionTicks;
        public PetBite(int seed,BiteTuning tuning,float aggression=.5f)
        {
            random=new System.Random(seed); this.tuning=tuning;
            this.aggression=Mathf.Clamp01(aggression);
        }
        public void Cancel() { HomingTicks=0; Jaw=0; preparation=0; lunge=0; snap=0; closeAttempts=0; stance=0; }
        // Zero-damage rival impact: 30 stun / .9 breed resistance / 3 bite resistance.
        public const int RivalHitStunTicks=11;
        public void ReceiveHit() { recovery=Math.Max(recovery,RivalHitStunTicks); Cancel(); }
        public void AdvanceCaptured(float seconds,bool struggling)
        {
            if(float.IsNaN(seconds)||float.IsInfinity(seconds)||seconds<=0) return;
            clock+=Mathf.Min(seconds,.1f);
            while(clock>=.025f)
            {
                clock-=.025f; if(recovery>0) recovery--; if(lungeDelay>0) lungeDelay--;
                HomingTicks=preparation=lunge=snap=closeAttempts=stance=0;
                AdvanceJawDelay();
                // Lizard.Update's captive response: +0.1 + 0.1 * health.
                // Desktop rivals remain at full health; this does not apply injury.
                if(struggling) Jaw=Mathf.Min(1,Jaw+.2f);
            }
        }
        public void EscapeSnap() => Snap(false);
        public BiteDecision Advance(float seconds,bool engaged,bool canBite,bool near,bool contact,bool aligned=true,bool canLunge=true,bool canHome=false,float? rivalDistance=null)
        {
            HomingTicks=0;
            if(float.IsNaN(seconds)||float.IsInfinity(seconds)||seconds<=0) return BiteDecision.None;
            if(rivalDistance.HasValue && (float.IsNaN(rivalDistance.Value)||float.IsInfinity(rivalDistance.Value)||rivalDistance.Value<0)) return BiteDecision.None;
            clock+=Mathf.Min(seconds,.1f); BiteDecision decision=BiteDecision.None;
            while(clock>=.025f)
            {
                clock-=.025f; if(snap>0) snap--; if(recovery>0) recovery--;
                if(lungeDelay>0) lungeDelay--; if(stance>0) stance--;
                if(!engaged || !canBite || tuning==null)
                { Cancel(); AdvanceJawDelay(); continue; }
                if(recovery>0)
                { Jaw=0; preparation=0; lunge=0; stance=0; AdvanceJawDelay(); continue; }
                AdvanceJawDelay();
                if(!canLunge) { lunge=0; preparation=0; stance=0; }
                // LizardAI.AggressiveBehavior sets the visible rival's jaw from head distance.
                if(rivalDistance.HasValue && lunge==0 && preparation==0)
                    Jaw=Mathf.InverseLerp(400,90+tuning.Forward,rivalDistance.Value);
                if(lunge>0)
                {
                    lunge--; Jaw=1;
                    if(contact && random.NextDouble()<tuning.Chance) { decision=BiteDecision.Hit; Snap(); }
                    else if(lunge==0) { decision=BiteDecision.Miss; Snap(); }
                    continue;
                }
                // AttemptBite is independent of Lounge: actual mouth contact can snap a ready jaw.
                if(contact)
                {
                    preparation=0;
                    if(JawReadyForBite)
                    {
                        if(random.NextDouble()<tuning.Chance) { decision=BiteDecision.Hit; Snap(false); }
                        else if(++closeAttempts>=6) { decision=BiteDecision.Miss; Snap(false); }
                    }
                    else Jaw=Mathf.Min(1,Jaw+.05f);
                    continue;
                }
                closeAttempts=0;
                if(!near) { preparation=0; stance=0; if(!rivalDistance.HasValue) Jaw=Mathf.Max(0,Jaw-.05f); continue; }
                if(preparation>0)
                {
                    if(!canLunge || !aligned) { preparation=0; continue; }
                    Jaw=Mathf.Lerp(Jaw,.2f,.2f);
                    if(++preparation>=tuning.PreparationTicks)
                    {
                        preparation=0; stance=0; lunge=tuning.LungeTicks;
                        lungeDelay=tuning.LungeTicks+tuning.LungeDelayTicks*(random.NextDouble()<tuning.DoubleLungeDelayChance?2:1);
                    }
                    continue;
                }
                // Ready the jaw on approach, including flight; only a grounded, aligned pet lunges.
                if(!rivalDistance.HasValue) Jaw=Mathf.Min(1,Jaw+.05f);
                if(canHome && canLunge && aligned && JawReadyForBite && decision!=BiteDecision.Hit && decision!=BiteDecision.Miss)
                { HomingTicks++; decision=BiteDecision.Home; }
                if(!canLunge || !aligned) { preparation=0; continue; }
                if(lungeDelay==0 && random.NextDouble()<tuning.LungeChance)
                { preparation=1; stance=0; HomingTicks=0; if(decision==BiteDecision.Home) decision=BiteDecision.None; }
                else if(stance==0 && random.NextDouble()<Mathf.Lerp(.025f,.05f,aggression)) stance=random.Next(20,50);
                if(stance>0) Jaw=1;
            }
            return decision;
        }
        void AdvanceJawDelay()
        {
            if(tuning==null) return;
            // Lizard.Update: only an open jaw spends bite delay. A closed or
            // occupied mouth rebuilds it, including throughout CarryObject.
            if(Jaw>.9f) delay=Math.Max(0,delay-1);
            else delay=Math.Min(tuning.DelayTicks,delay+1);
        }
        void Snap(bool afterLunge=true) { HomingTicks=0; Jaw=0; delay=tuning.DelayTicks; snap=5; lunge=0; preparation=0; stance=0; recovery=afterLunge?tuning.RecoveryTicks:0; closeAttempts=0; }
    }
}
