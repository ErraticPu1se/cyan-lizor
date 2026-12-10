using System;
using System.Collections.Generic;
using UnityEngine;
using static CyanPreview.ReferenceContext;
namespace CyanPreview
{
    // Opt-in reproducible placement for profiling a real Windows overlay. Never active in normal use.
    public sealed class DesktopPerformanceScenario : MonoBehaviour
    {
        string scenario;
        float started;
        bool placed;
        PetPredation predation;
        string predationStage;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            string value=Environment.GetEnvironmentVariable("LIZOR_DESKTOP_SCENARIO");
            if(string.IsNullOrEmpty(value) || Array.IndexOf(Environment.GetCommandLineArgs(),"--desktop-pet")<0) return;
            var runner=new GameObject("Opt-in desktop performance scenario").AddComponent<DesktopPerformanceScenario>();
            runner.scenario=value; runner.started=Time.realtimeSinceStartup;
        }
        void LateUpdate()
        {
            var host=FindObjectOfType<DesktopApp>();
            if(!placed && Time.realtimeSinceStartup-started>4 && host!=null && (bool)Get(host,"ready"))
            {
                var pets=(List<DesktopPet>)Get(host,"pets");
                bool far=scenario.Contains("far"); bool fight=scenario.Contains("fight");
                for(int i=0;i<pets.Count;i++)
                {
                    var p=pets[i]; var native=(WindowsDesktop)Get(host,"native");
                    var position=new Vector2((i-(pets.Count-1)*.5f)*(far?550:110),-native.WorkArea.height/2+16*p.Config.scale);
                    p.Motion.ShiftWithSurface(p.Local(position)-p.Motion.Position);
                }
                if(fight && pets.Count>1)
                {
                    var settings=(DesktopSettings)Get(host,"settings"); settings.allowFighting=true;
                    var scuffle=new PetScuffle(); scuffle.TryStartManual();
                    ((Dictionary<string,PetScuffle>)Get(host,"scuffles"))[pets[0].Config.key+"|"+pets[1].Config.key]=scuffle;
                }
                if(scenario=="predation-capture" && pets.Count>1)
                {
                    // Controlled player smoke test; natural chase and escape have separate regression checks.
                    Call(host,"CancelPredations"); Call(host,"ClearGrapples");
                    ((Dictionary<string,PetScuffle>)Get(host,"scuffles")).Clear();
                    pets[1].Motion.ShiftWithSurface(pets[1].Local(pets[0].Motion.BitePoint*pets[0].Config.scale)-pets[1].Motion.Position);
                    if(!(bool)Call(host,"TryCapturePrey",pets[0],pets[1],0)) throw new InvalidOperationException("Predation smoke capture failed");
                    predation=((List<PetPredation>)Get(host,"predations"))[0];
                    Set(predation.Grip,"escapeTicks",int.MaxValue);
                }
                placed=true; Debug.Log("DESKTOP_PERFORMANCE_SCENARIO "+scenario+" pets="+pets.Count);
            }
            if(predation!=null)
            {
                string stage=predation.Prey.HiddenForRespawn?"Hidden":predation.RespawnTicks==0?"Respawned":predation.Route.Stage.ToString();
                if(stage!=predationStage)
                { predationStage=stage; Debug.Log("PREDATION_PLAYER_STAGE "+stage+" time="+Time.realtimeSinceStartup+" prey="+predation.Prey.WorldPosition+" identity="+predation.Prey.Pet.PetId); }
            }
            if(Time.realtimeSinceStartup-started>35) Application.Quit();
        }
    }
}
