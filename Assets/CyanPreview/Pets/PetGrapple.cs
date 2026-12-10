using System.Collections.Generic;
using UnityEngine;
namespace CyanPreview
{
    public sealed class GrappleTuning
    {
        public readonly float EscapeBiteChance;
        public GrappleTuning(float escapeBiteChance) { EscapeBiteChance=escapeBiteChance; }
    }
    // Desktop adaptation of Lizard.CarryObject: a mouth-to-chunk grip, not a food owner
    // or a game Grasp (which requires a live abstract world and sprite containers).
    public sealed class PetGrapple
    {
        public readonly DesktopPet Holder, Caught;
        public bool PreyCarry { get; set; }
        readonly PetMotion holderMotion, caughtMotion;
        readonly int chunk;
        readonly System.Random random;
        readonly System.Random escapeRandom;
        int escapeTicks;
        float phase;
        public readonly int EscapeAttemptTicks;
        public bool EscapeAttempted => escapeTicks>=EscapeAttemptTicks;
        public PetGrapple(DesktopPet holder,DesktopPet caught,int chunk,int seed)
        {
            Holder=holder; Caught=caught; this.chunk=chunk;
            holderMotion=holder.Motion; caughtMotion=caught.Motion;
            random=new System.Random(seed); phase=(float)random.NextDouble()*Mathf.PI*2;
            escapeRandom=new System.Random(seed^9719);
            // Desktop pacing: a later, varied escape opportunity, not a grip timeout.
            EscapeAttemptTicks=escapeRandom.Next(32,49);
        }
        public bool Contains(DesktopPet pet) => pet==Holder || pet==Caught;
        public bool Valid(IReadOnlyList<DesktopPet> pets)
        {
            bool a=false,b=false;
            foreach(var p in pets) { a|=p==Holder; b|=p==Caught; }
            return a && b && Holder.Motion==holderMotion && Caught.Motion==caughtMotion
                && (PreyCarry ? !Holder.HiddenForRespawn && !Caught.HiddenForRespawn
                    && !Holder.Input.CapturesPointer && !Caught.Input.CapturesPointer
                    && holderMotion.State!=PetMotionState.Grabbed && caughtMotion.State!=PetMotionState.Grabbed
                    : PetContacts.Available(Holder) && PetContacts.Available(Caught)) && !holderMotion.CombatStunned;
        }
        public void Release()
        {
            holderMotion.Grappling=holderMotion.HoldingRival=false;
            holderMotion.CarryingPrey=false;
            caughtMotion.Grappling=false;
        }
        // Called once per shared 40 Hz physics tick. True requests a non-injuring escape hit.
        public bool Prepare()
        {
            holderMotion.Grappling=caughtMotion.Grappling=true; holderMotion.HoldingRival=true;
            holderMotion.CarryingPrey=PreyCarry;
            Holder.Bite.Cancel();
            // Preserve the lively connected-body motion throughout the hold.
            phase+=Mathf.Lerp(.035f,.07f,Caught.Pet.Personality.Nervous)*Mathf.PI*2;
            Wiggle(holderMotion,phase,1.8f);
            Wiggle(caughtMotion,phase+1.7f,2.4f);
            bool preparingEscape=!EscapeAttempted;
            Caught.Bite.AdvanceCaptured(.025f,preparingEscape);
            caughtMotion.RivalJaw=Caught.Bite.Jaw; caughtMotion.ContactJaw=true;
            caughtMotion.RivalBiting=caughtMotion.RivalLunging=caughtMotion.RivalPropelling=caughtMotion.RivalPreparing=caughtMotion.RivalStance=false;
            if(!preparingEscape) return false;
            escapeTicks++;
            // A failed/not-ready attempt is consumed, not retried every tick while held.
            return EscapeAttempted && Caught.Bite.JawReadyForBite
                && escapeRandom.NextDouble()<EscapeChance;
        }
        public float EscapeChance
        {
            get
            {
                float holderMass=TotalMass(Holder),caughtMass=TotalMass(Caught);
                return Caught.Pet.Species.Grappling.EscapeBiteChance*Mathf.Lerp(1,.1f,Mathf.InverseLerp(caughtMass,caughtMass*3,holderMass));
            }
        }
        static float TotalMass(DesktopPet pet)
        {
            float mass=0; for(int i=0;i<pet.Motion.BodyCount;i++) mass+=pet.Motion.BodyMass(i);
            return mass*pet.Config.scale*pet.Config.scale;
        }
        static void Wiggle(PetMotion motion,float phase,float strength)
        {
            var axis=(motion.BodyPosition(0)-motion.BodyPosition(2)).normalized;
            var kick=new Vector2(-axis.y,axis.x)*Mathf.Sin(phase)*strength;
            for(int i=0;i<3;i++) motion.ContactCorrection(i,Vector2.zero,kick*(i==1?-2:1));
        }
        public bool Solve(bool allowRandomRelease=true)
        {
            float sa=Holder.Config.scale,sb=Caught.Config.scale;
            var anchor=holderMotion.BitePoint*sa;
            var delta=caughtMotion.BodyPosition(chunk)*sb-anchor;
            var relative=caughtMotion.BodyVelocity(chunk)*sb-holderMotion.BodyVelocity(0)*sa;
            // Original stretch/relative-momentum escape rules, expressed in holder units.
            if(delta.magnitude/sa>70+caughtMotion.BodyRadius(chunk)*sb/sa
                || relative.magnitude/sa*caughtMotion.BodyMass(chunk)>30
                || (allowRandomRelease && random.NextDouble()<.0125)) return false;
            float ma=holderMotion.BodyMass(0)*sa*sa,mb=caughtMotion.BodyMass(chunk)*sb*sb;
            float share=mb/(ma+mb);
            var correction=Vector2.ClampMagnitude(delta,12*Mathf.Min(sa,sb))*.8f;
            holderMotion.ContactCorrection(0,correction*share/sa,relative*.65f*share/sa);
            caughtMotion.ContactCorrection(chunk,-correction*(1-share)/sb,-relative*.65f*(1-share)/sb);
            return true;
        }
    }
}
