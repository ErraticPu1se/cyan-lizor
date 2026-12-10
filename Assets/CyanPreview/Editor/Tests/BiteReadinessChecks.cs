using System;
using UnityEngine;
namespace CyanPreview.Editor
{
    public static class BiteReadinessChecks
    {
        static void Check(bool condition,string message) { if(!condition) throw new Exception(message); }
        public static void Run()
        {
            RivalDistance();
            var tune=new BiteTuning(25,0,90,1.4f,1,12,lungeChance:0);
            var bite=new PetBite(7,tune);
            // Holding closes the jaw; a long hold must not bank a ready next bite.
            for(int i=0;i<100;i++) bite.Advance(.025f,true,false,true,true);
            Check(bite.Jaw==0 && bite.CooldownTicks==12 && !bite.JawReadyForBite,"Occupied jaw spent its bite delay");
            for(int i=0;i<30 && bite.Jaw<=.9f;i++)
            {
                Check(bite.Advance(.025f,true,true,false,true,true,false)==BiteDecision.None,"Bit before jaw opened");
                Check(bite.CooldownTicks==12,"Partly open jaw spent bite delay");
            }
            Check(bite.Jaw>.9f,"Released mouth never opened");
            for(int i=0;i<11;i++)
                Check(bite.Advance(.025f,true,true,false,true,true,false)==BiteDecision.None,"Release bypassed the open-jaw readiness period");
            Check(bite.Advance(.025f,true,true,false,true,true,false)==BiteDecision.Hit,"Ready jaw failed to bite actual contact");
            Check(bite.Jaw==0 && bite.CooldownTicks==12,"Snap failed to close/rearm jaw");

            for(int i=0;i<50;i++) bite.Advance(.025f,true,true,true,false,true,false);
            Check(bite.JawReadyForBite,"Approach never readied jaw without contact");
            var jaw=bite.Jaw; int delay=bite.CooldownTicks;
            bite.Advance(0,true,false,false,false); bite.Advance(float.NaN,true,false,false,false);
            Check(bite.Jaw==jaw && bite.CooldownTicks==delay,"Pause or invalid time changed readiness");
            bite.Cancel();
            for(int i=0;i<5;i++) bite.Advance(.025f,false,false,false,false);
            Check(bite.CooldownTicks==5,"Closed jaw did not progressively rebuild delay");
            bite.ReceiveHit();
            for(int i=0;i<PetBite.RivalHitStunTicks-1;i++)
                Check(bite.Advance(.025f,true,true,true,true)==BiteDecision.None && bite.Jaw==0,"Stunned jaw readied an attack");
            Check(bite.CooldownTicks==12,"Stun spent readiness while jaw was closed");

            int expectedHits=-1,expectedDelay=-1; float expectedJaw=-1;
            foreach(float dt in new[]{.0125f,.025f,.1f})
            {
                var timed=new PetBite(7,tune); int hits=0;
                for(int i=0;i<Mathf.RoundToInt(5/dt);i++)
                    if(timed.Advance(dt,true,true,false,true,true,false)==BiteDecision.Hit) hits++;
                Check(hits>0 && (expectedHits<0 || hits==expectedHits && timed.CooldownTicks==expectedDelay && Mathf.Abs(timed.Jaw-expectedJaw)<.001f),"Readiness depends on render frame rate");
                expectedHits=hits; expectedDelay=timed.CooldownTicks; expectedJaw=timed.Jaw;
            }
            Debug.Log("BITE_JAW_READINESS_HOLD_RELEASE_PAUSE_STUN_CADENCE_CHECK_PASSED");
        }
        static void RivalDistance()
        {
            foreach(string species in new[]{"cyan","white"})
            {
                var tuning=LizardSpecies.Find(species).Biting;
                var bite=new PetBite(7,tuning);
                foreach(float distance in new[]{500f,400f,257.5f,115f,257.5f,500f})
                {
                    bite.Advance(.025f,true,true,false,false,canLunge:false,rivalDistance:distance);
                    Check(Mathf.Abs(bite.Jaw-Mathf.InverseLerp(400,115,distance))<.001f,"Rival jaw failed to follow approach/retreat distance: "+species);
                }
                for(int i=0;i<30;i++) bite.Advance(.025f,true,false,false,false,rivalDistance:100);
                Check(bite.Jaw==0,"Occupied rival jaw opened: "+species);
                bite.Advance(.025f,true,true,false,false,canLunge:false,rivalDistance:100);
                int delay=species=="cyan"?12:15;
                Check(bite.Jaw==1 && bite.CooldownTicks==delay,"Rival distance bypassed breed bite delay: "+species);
                for(int i=1;i<delay;i++)
                {
                    bite.Advance(.025f,true,true,false,false,canLunge:false,rivalDistance:100);
                    Check(!bite.JawReadyForBite,"Rival bite readied early: "+species);
                }
                bite.Advance(.025f,true,true,false,false,canLunge:false,rivalDistance:100);
                Check(bite.JawReadyForBite,"Breed bite delay never completed: "+species);
                foreach(float invalid in new[]{float.NaN,float.PositiveInfinity,-1f})
                    bite.Advance(.025f,true,true,false,false,canLunge:false,rivalDistance:invalid);
                bite.Advance(0,true,true,false,false,canLunge:false,rivalDistance:500);
                Check(bite.Jaw==1 && bite.JawReadyForBite,"Invalid distance/pause changed rival readiness");
                bite.ReceiveHit(); bite.Advance(.025f,true,true,false,false,canLunge:false,rivalDistance:100);
                Check(bite.Jaw==0,"Rival distance reopened a stunned jaw");
            }
            Debug.Log("CYAN_WHITE_RIVAL_DISTANCE_AND_BREED_READINESS_CHECK_PASSED");
        }
    }
}
