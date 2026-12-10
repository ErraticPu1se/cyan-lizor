using UnityEngine;
namespace CyanPreview
{
    // Species caution is gradual; losing an ordinary rivalry still uses bounded withdrawal.
    public sealed class PetConflictResponse
    {
        readonly float dominance,nervous,bravery;
        float pressure,retreat,cooldown,routeRefresh,safeTime;
        Vector2 routePosition;
        public const float RetreatTimeout=10;
        public bool HasYielded { get; private set; }
        public bool AvoidingSpecies { get; private set; }
        public float FearLevel { get; private set; }
        public bool Retreating => AvoidingSpecies || retreat>0;
        public float RetreatSpeed => AvoidingSpecies?Mathf.Lerp(.45f,.95f,Mathf.InverseLerp(.15f,.75f,FearLevel)):.8f;
        public Vector2? Destination { get; set; }
        public PetConflictResponse(float dominance,float nervous,float bravery=.5f)
        { this.dominance=Trait(dominance); this.nervous=Trait(nervous); this.bravery=Trait(bravery); }
        static float Trait(float value) => float.IsNaN(value)||float.IsInfinity(value)?.5f:Mathf.Clamp01(value);
        public static float StartBodyLengths(float aggression,float bravery) => 3+3*Trait(aggression)+Trait(bravery);
        void BeginRetreat()
        { HasYielded=true; retreat=RetreatTimeout; cooldown=retreat+8; Destination=null; routeRefresh=0; }
        public void ObserveFear(float dt,float relationship,float distanceBodies,bool pursued,bool threatening=false)
        {
            if(float.IsNaN(dt)||float.IsInfinity(dt)||dt<=0 || float.IsNaN(relationship)||float.IsInfinity(relationship)
                || float.IsNaN(distanceBodies)||float.IsInfinity(distanceBodies)) return;
            dt=Mathf.Min(dt,.1f);
            float proximity=Mathf.InverseLerp(7,1.5f,distanceBodies);
            float target=relationship<=0?0:Mathf.Clamp01(relationship*(.5f+2*proximity)*Mathf.Lerp(.85f,1.2f,nervous)
                +(pursued?.45f:threatening?.15f:0));
            FearLevel=Mathf.MoveTowards(FearLevel,target,dt*(target>FearLevel?(pursued?2:Mathf.Lerp(.35f,.8f,nervous)):.35f));
            if(!HasYielded && FearLevel>=Mathf.Lerp(.25f,.42f,bravery))
            { HasYielded=true; AvoidingSpecies=true; retreat=0; safeTime=0; Destination=null; routeRefresh=0; }
        }
        public void ObserveSeparation(float dt,bool separated)
        {
            if(!AvoidingSpecies || float.IsNaN(dt)||float.IsInfinity(dt)||dt<=0) return;
            safeTime=separated?safeTime+Mathf.Min(dt,.1f):0;
            if(safeTime>=.75f) CompleteRetreat();
        }
        public void Advance(float dt)
        {
            if(float.IsNaN(dt)||float.IsInfinity(dt)||dt<=0) return;
            dt=Mathf.Min(dt,.1f); cooldown=Mathf.Max(0,cooldown-dt); routeRefresh-=dt;
            if(retreat>0) { retreat=Mathf.Max(0,retreat-dt); if(retreat==0) CompleteRetreat(); }
        }
        public void NoticeHit(float opponentDominance)
        {
            if(HasYielded || cooldown>0) return;
            pressure+=.3f+nervous*.3f+Mathf.Max(0,Trait(opponentDominance)-dominance)*.25f;
        }
        public void ObserveThreat(float dt,float opponentDominance,bool threatening,bool canRetreat)
        {
            if(HasYielded || cooldown>0 || float.IsNaN(dt)||float.IsInfinity(dt)||dt<=0) return;
            dt=Mathf.Min(dt,.1f);
            pressure=Mathf.Max(0,pressure+(threatening?.15f+.65f*nervous+.4f*Mathf.Max(0,Trait(opponentDominance)-dominance):-.3f)*dt);
            if(canRetreat && pressure>1.6f+.8f*dominance) BeginRetreat();
        }
        public void CompleteRetreat() { AvoidingSpecies=false; retreat=safeTime=0; cooldown=8; Destination=null; }
        public Vector2 RetreatTarget(Vector2 position,Vector2 rival,float escapeRange,float bodyLength,IPetSurfaces surfaces)
        {
            float clearance=Vector2.Distance(position,rival);
            bool stalled=Destination.HasValue && routeRefresh<=0 && Vector2.Distance(position,routePosition)<bodyLength*.1f;
            if(Destination.HasValue && !stalled && Vector2.Distance(position,Destination.Value)>bodyLength*.25f)
            {
                var next=surfaces.Approach(position,Destination.Value,bodyLength*.5f);
                bool safeStep=Vector2.Distance(next,rival)>=clearance-bodyLength*.1f;
                if(safeStep && (routeRefresh>0 || Vector2.Distance(Destination.Value,rival)>=escapeRange))
                {
                    if(routeRefresh<=0) { routeRefresh=.75f; routePosition=position; }
                    return Destination.Value;
                }
            }
            var previous=Destination;
            var away=position-rival; if(away.sqrMagnitude<.01f) away=Vector2.right;
            float angle=Mathf.Atan2(away.y,away.x),bestScore=float.NegativeInfinity;
            var best=position;
            for(int i=0;i<16;i++)
            {
                float heading=angle+i*Mathf.PI/8;
                var candidate=surfaces.Nearest(rival+new Vector2(Mathf.Cos(heading),Mathf.Sin(heading))*(escapeRange+bodyLength*.5f),out _);
                if(stalled && previous.HasValue && Vector2.Distance(candidate,previous.Value)<bodyLength*.5f) continue;
                var probe=position; float minimum=clearance;
                for(int step=0;step<20 && Vector2.Distance(probe,candidate)>bodyLength*.25f;step++)
                {
                    var next=surfaces.Approach(probe,candidate,bodyLength*.5f);
                    if(Vector2.Distance(next,probe)<.01f) break;
                    probe=next; minimum=Mathf.Min(minimum,Vector2.Distance(probe,rival));
                }
                if(Vector2.Distance(probe,position)<1 || minimum<clearance-bodyLength*.2f) continue;
                float score=Vector2.Distance(probe,rival)-.1f*Vector2.Distance(candidate,position);
                if(previous.HasValue) score+=bodyLength*.35f*Vector2.Dot((candidate-position).normalized,(previous.Value-position).normalized);
                if(score>bestScore) { bestScore=score; best=candidate; }
            }
            routeRefresh=.75f; routePosition=position; Destination=best;
            return best;
        }
        public void Cancel()
        { pressure=retreat=FearLevel=safeTime=0; AvoidingSpecies=false; if(HasYielded) cooldown=Mathf.Min(cooldown,8); HasYielded=false; Destination=null; }
    }
}