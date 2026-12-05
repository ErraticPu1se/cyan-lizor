using System.Collections.Generic;
using UnityEngine;
namespace CyanPreview
{
    // Desktop adaptation of Lizard.CarryObject: a mouth-to-chunk grip, not a food owner
    // or a game Grasp (which requires a live abstract world and sprite containers).
    public sealed class PetGrapple
    {
        public readonly DesktopPet Holder, Caught;
        readonly PetMotion holderMotion, caughtMotion;
        readonly int chunk;
        readonly System.Random random;
        float phase;
        public PetGrapple(DesktopPet holder,DesktopPet caught,int chunk,int seed)
        {
            Holder=holder; Caught=caught; this.chunk=chunk;
            holderMotion=holder.Motion; caughtMotion=caught.Motion;
            random=new System.Random(seed); phase=(float)random.NextDouble()*Mathf.PI*2;
        }
        public bool Contains(DesktopPet pet) => pet==Holder || pet==Caught;
        public bool Valid(IReadOnlyList<DesktopPet> pets)
        {
            bool a=false,b=false;
            foreach(var p in pets) { a|=p==Holder; b|=p==Caught; }
            return a && b && Holder.Motion==holderMotion && Caught.Motion==caughtMotion
                && PetContacts.Available(Holder) && PetContacts.Available(Caught);
        }
        public void Release()
        {
            holderMotion.Grappling=false; holderMotion.HoldingRival=false;
            caughtMotion.Grappling=false;
        }
        public void Prepare()
        {
            holderMotion.Grappling=caughtMotion.Grappling=true; holderMotion.HoldingRival=true;
            Holder.Bite.Cancel();
            // Lizard.Act's body wiggle: opposed front/middle/rear forces bend the
            // original connected body. A phase offset gives the captive its own struggle.
            phase+=Mathf.Lerp(.035f,.07f,Caught.Pet.Personality.Nervous)*Mathf.PI*2;
            Wiggle(holderMotion,phase,1.8f);
            Wiggle(caughtMotion,phase+1.7f,2.4f);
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
                || (allowRandomRelease && random.NextDouble()<.025)) return false;
            float ma=holderMotion.BodyMass(0)*sa*sa,mb=caughtMotion.BodyMass(chunk)*sb*sb;
            float share=mb/(ma+mb);
            var correction=Vector2.ClampMagnitude(delta,12*Mathf.Min(sa,sb))*.8f;
            holderMotion.ContactCorrection(0,correction*share/sa,relative*.65f*share/sa);
            caughtMotion.ContactCorrection(chunk,-correction*(1-share)/sb,-relative*.65f*(1-share)/sb);
            return true;
        }
    }
}
