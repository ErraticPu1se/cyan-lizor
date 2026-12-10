using System.Collections.Generic;
using UnityEngine;
namespace CyanPreview
{
    public sealed partial class DesktopApp
    {
        readonly List<PetGrapple> grapples=new List<PetGrapple>();
        readonly System.Random grappleRandom=new System.Random(7319);
        PetGrapple GripFor(DesktopPet pet) => grapples.Find(g=>g.Contains(pet));
        void ReleaseGrip(PetGrapple grip)
        {
            grip.Release(); grapples.Remove(grip);
        }
        void ClearGrapples()
        {
            foreach(var grip in grapples) grip.Release();
            grapples.Clear();
        }
        void ValidateGrapples()
        {
            for(int i=grapples.Count-1;i>=0;i--)
                if(!settings.allowFighting || !grapples[i].Valid(pets)) ReleaseGrip(grapples[i]);
        }
        bool TryStartGrapple(DesktopPet holder,DesktopPet caught,int chunk)
        {
            if(!settings.allowFighting || chunk<0 || chunk>=caught.Motion.BodyCount
                || !PetContacts.Available(holder) || !PetContacts.Available(caught)
                || holder.Motion.CombatStunned
                || food.Holder==holder.Config.key || GripFor(holder)!=null || GripFor(caught)!=null) return false;
            float a=0,b=0;
            for(int i=0;i<3;i++) { a+=holder.Motion.BodyMass(i); b+=caught.Motion.BodyMass(i); }
            // Lizard.Bite permits a rival grab only below 1.2 times the attacker's mass.
            if(b*caught.Config.scale*caught.Config.scale>=a*holder.Config.scale*holder.Config.scale*1.2f) return false;
            var grip=new PetGrapple(holder,caught,chunk,grappleRandom.Next());
            grapples.Add(grip); holder.Motion.Grappling=caught.Motion.Grappling=true;
            holder.Motion.HoldingRival=true; holder.Bite.Cancel();
            return true;
        }
        void PrepareGrapples()
        {
            if(settings.paused) return;
            ValidateGrapples();
            for(int i=grapples.Count-1;i>=0;i--)
            {
                var grip=grapples[i];
                if(!grip.Holder.PredationFrozen && grip.Prepare()) EscapeGrip(grip);
            }
        }
        void EscapeGrip(PetGrapple grip)
        {
            var captive=grip.Caught; var holder=grip.Holder;
            int closest=0; float distance=float.MaxValue;
            for(int i=0;i<holder.Motion.BodyCount;i++)
            {
                float d=Vector2.Distance(captive.WorldPosition,holder.Motion.BodyPosition(i)*holder.Config.scale);
                if(d<distance) { closest=i; distance=d; }
            }
            var target=holder.Motion.BodyPosition(closest)*holder.Config.scale;
            ReleaseGrip(grip);
            // Lizard.DamageAttackClosestChunk interrupts the holder through stun.
            // Reuse the desktop zero-damage impact; do not roll another grab here.
            captive.Bite.EscapeSnap(); captive.Motion.RivalJaw=0; captive.Motion.RivalBiting=true;
            captive.Motion.BiteToward(captive.Local(target)); captive.Audio?.Bite(true);
            holder.Motion.ReceiveCombatHit(closest,(target-captive.WorldPosition).normalized);
            holder.Bite.ReceiveHit(); holder.Conflict.NoticeHit(captive.Pet.Personality.Dominance);
        }
        void SolveGrapples()
        {
            if(settings.paused) return;
            for(int i=grapples.Count-1;i>=0;i--)
                if(!grapples[i].Holder.PredationFrozen && !grapples[i].Solve(!grapples[i].PreyCarry)) ReleaseGrip(grapples[i]);
        }
        void AdvanceContactBites(float dt,HashSet<string> engaged)
        {
            for(int i=0;i<pets.Count;i++) for(int j=i+1;j<pets.Count;j++)
            {
                var a=pets[i]; var b=pets[j];
                if(a.PredationCooldown>0 || b.PredationCooldown>0) continue;
                if(scuffles.TryGetValue(a.Config.key+"|"+b.Config.key,out var encounter) && encounter.Phase==ScufflePhase.Cooldown) continue;
                if(engaged.Contains(a.Config.key) || engaged.Contains(b.Config.key)
                    || a.Motion.Grappling || b.Motion.Grappling
                    || !PetContacts.Available(a) || !PetContacts.Available(b)) continue;
                int ca=PetContacts.BiteContact(a,b,out _),cb=PetContacts.BiteContact(b,a,out _);
                if(ca<0 && cb<0) continue;
                engaged.Add(a.Config.key); engaged.Add(b.Config.key);
                a.Motion.RivalLunging=b.Motion.RivalLunging=false;
                // Physical proximity can produce ordinary snaps with aggression disabled.
                // Do not assign a rival destination, lunge, or interrupt normal roaming.
                var da=a.Bite.Advance(dt,true,food.Holder!=a.Config.key && !a.Motion.CombatStunned,false,ca>=0,true,false);
                var db=b.Bite.Advance(dt,true,food.Holder!=b.Config.key && !b.Motion.CombatStunned,false,cb>=0,true,false);
                ApplyBite(a,b,da,ca); ApplyBite(b,a,db,cb);
                a.Motion.ContactJaw=b.Motion.ContactJaw=true;
                a.Motion.RivalJaw=a.Bite.Jaw; b.Motion.RivalJaw=b.Bite.Jaw;
                a.Motion.RivalBiting=a.Bite.Snapping; b.Motion.RivalBiting=b.Bite.Snapping;
            }
        }
    }
}
