using UnityEngine;
namespace CyanPreview
{
    // One live pet carried by another; never claims the offered-food slot.
    public sealed class PetPredation
    {
        public readonly DesktopPet Hunter, Prey;
        public readonly PetMotion HunterMotion, PreyMotion;
        public readonly PetGrapple Grip;
        public readonly PetFeeding Route=new PetFeeding();
        public int RespawnTicks=-1;
        public bool HunterReturned;
        public bool Consumed => RespawnTicks>=0;
        public bool Complete => HunterReturned && RespawnTicks==0;
        public PetPredation(DesktopPet hunter,DesktopPet prey,PetGrapple grip)
        { Hunter=hunter; Prey=prey; Grip=grip; HunterMotion=hunter.Motion; PreyMotion=prey.Motion; }
        public static float Interest(DesktopPet hunter,DesktopPet prey)
        {
            float preference=hunter.Pet.Species.PreyInterestIn(prey.Pet.Species.Id);
            if(float.IsNaN(preference)||float.IsInfinity(preference)||preference<=0) return 0;
            float proximity=Mathf.Clamp01(1-Vector2.Distance(hunter.WorldPosition,prey.WorldPosition)/PetContacts.PairFightRange(hunter,prey));
            return preference*Mathf.Lerp(.5f,1.5f,hunter.Pet.Personality.Aggression)
                *Mathf.Lerp(.75f,1.25f,hunter.Pet.Personality.Bravery)*Mathf.Lerp(.5f,1,proximity);
        }
    }
}
