using System;
using UnityEngine;
namespace CyanPreview.Editor
{
    public static class FearResponseChecks
    {
        static void Check(bool value,string message) { if(!value) throw new Exception(message); }
        static void Watch(PetConflictResponse response,float seconds,float fear,float distance,bool pursued=false)
        {
            for(int i=0;i<Mathf.RoundToInt(seconds/.025f);i++)
            { response.Advance(.025f); response.ObserveFear(.025f,fear,distance,pursued); }
        }
        public static void Run()
        {
            var calm=new PetConflictResponse(.5f,.5f,.5f);
            Watch(calm,5,.2f,6); Check(!calm.Retreating && calm.FearLevel>0,"Distant passive Cyan caused panic");
            var cyan=new PetConflictResponse(.5f,.5f,.5f); var white=new PetConflictResponse(.5f,.5f,.5f);
            Watch(cyan,.025f,.2f,2); Check(!cyan.Retreating,"Species fear switched instantly to full retreat");
            Watch(cyan,2,.2f,2); Watch(white,2,.1f,2);
            Check(cyan.Retreating && !white.Retreating && cyan.FearLevel>white.FearLevel,"Relationship intensity no longer changes fear response");
            var cautious=new PetConflictResponse(.5f,.5f,0); var brave=new PetConflictResponse(.5f,.5f,1);
            Watch(cautious,2,.2f,3); Watch(brave,2,.2f,3);
            Check(cautious.Retreating && !brave.Retreating,"Bravery did not affect species fear threshold");
            var hunted=new PetConflictResponse(.5f,.5f,1);
            Watch(hunted,.25f,.2f,5,true); Check(hunted.AvoidingSpecies,"An actual hunt did not prompt quick avoidance");
            float level=hunted.FearLevel; hunted.ObserveFear(0,.2f,1,true); hunted.ObserveSeparation(0,true);
            Check(hunted.FearLevel==level && hunted.Retreating,"Pause changed fear state");
            Watch(hunted,12,.2f,2,true);
            Check(hunted.Retreating,"Species avoidance stopped at the old ten-second timeout");
            for(int i=0;i<20;i++) hunted.ObserveSeparation(.025f,true);
            hunted.ObserveSeparation(.025f,false);
            for(int i=0;i<29;i++) hunted.ObserveSeparation(.025f,true);
            Check(hunted.Retreating,"A brief safe-distance crossing ended flight");
            for(int i=0;i<2;i++) hunted.ObserveSeparation(.025f,true);
            Check(!hunted.Retreating && hunted.HasYielded,"Sustained safe distance failed to finish avoidance");
            hunted.Cancel(); Check(hunted.FearLevel==0 && !hunted.HasYielded,"Disabling encounters retained fear state");

            var surface=new BackgroundSurfaces(new Rect(-500,-500,1000,1000));
            var route=new PetConflictResponse(0,1);
            var position=new Vector2(475,0); var rival=new Vector2(450,0);
            var target=route.RetreatTarget(position,rival,300,50,surface);
            Check(Vector2.Distance(target,rival)>=300,"Boundary avoidance failed to find clearance");
            for(int i=0;i<20;i++)
            {
                route.Advance(.025f);
                Check(route.RetreatTarget(position,rival+Vector2.right*i*.2f,300,50,surface)==target,"Small threat movement caused escape target churn");
            }
            var edge=new FrameSurfaces(new Rect(-500,-500,1000,1000));
            position=new Vector2(500,-100); rival=new Vector2(500,50);
            target=new PetConflictResponse(0,1).RetreatTarget(position,rival,300,50,edge);
            var probe=position;
            for(int i=0;i<20;i++)
            {
                probe=edge.Approach(probe,target,25);
                Check(Vector2.Distance(probe,rival)>=140,"Escape route crossed toward the threat despite a safe endpoint");
            }
            Check(target.y<position.y,"Edge route turned toward Cyan");
            Debug.Log("GRADUAL_SPECIES_FEAR_STABLE_SAFE_ROUTE_CHECKS_PASSED");
        }
        public static void Verify() => Run();
        public static void Windows()
        {
            Run(); PreviewBuild.CreateScene();
            var report=UnityEditor.BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/Preview.unity"},"Builds/FearAndPanel1/Lizor.exe",UnityEditor.BuildTarget.StandaloneWindows64,UnityEditor.BuildOptions.None);
            Check(report.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded,"Fear/panel build failed");
            Debug.Log("FEAR_PANEL_PLAYER_BUILD_PASSED");
        }
    }
}
