namespace CyanPreview
{
    sealed class BlueSpecies : LizardSpecies
    {
        public override string Id => "blue";
        public override string DisplayName => "Blue lizard";
        public override float RivalSightRange => 950;
        public override GrappleTuning Grappling { get; } = new GrappleTuning(.5f);
        public override bool CanTongueFeed => true;
        public override TongueTuning Tongue { get; } = new TongueTuning(140,190*1.1f,10,5,26,0,.07f,"lizSpit1B");
        public override float FearOf(string speciesId) => speciesId=="cyan"?.2f:speciesId=="white"?.1f:0;
        // LizardBreeds baseSpeed 3.2, scaled to the existing cyan desktop drive (2.4 / 4.85).
        public override MovementCapabilities Movement { get; } = new MovementCapabilities(true,3.2f*2.4f/4.85f,
            climbPoles:true,climbBackgrounds:true);
        public override BiteTuning Biting { get; } = new BiteTuning(20,0,90,1.4f,.4f,14,
            lungeRange:80,lungeSpeed:2.5f,preparationTicks:35,crouchMovement:-.3f,
            lungeChance:.01f,lungeDelayTicks:310,doubleLungeDelayChance:.8f,propulsionTicks:8,recoveryTicks:20);
        public override string VoiceSound(int seed) => "LizardVoiceBlueA";
        public override string AffectionSound(int seed) => "LizardLoveVoiceGen"+"AB"[(int)((uint)seed%2)];
        public override string[] ImpactSounds { get; } = new[]{"thuds1A","bassOnly","thuds1E"};
        internal override object CreateLizard(ReferenceContext context,int spawner,int seed)
            => LizardBodyFactory.Create(context,spawner,seed,Id);
    }
}
