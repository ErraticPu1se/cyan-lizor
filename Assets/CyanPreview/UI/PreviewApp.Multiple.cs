using System.Collections.Generic;
using UnityEngine;
namespace CyanPreview
{
    public sealed partial class PreviewApp
    {
        readonly List<DesktopPetConfiguration> extraPets=new List<DesktopPetConfiguration>();
        const string AttentionLabelsKey="Lizor.ShowAttentionLabels";
        bool showAttentionLabels=true;
        bool primaryPresent=true, allowFighting;
        bool fightingTestOpen;
        string scuffleFirst, scuffleSecond;
        int scuffleRequest;
        DesktopSocialStatus socialStatus;
        float nextSocialRead;
        DesktopSettings DesktopConfiguration()
        {
            var settings=PrimaryConfiguration(); var roster=new List<DesktopPetConfiguration>();
            if(primaryPresent) roster.Add(DesktopPetConfiguration.From(settings,"primary",primaryName??presets?.Data.Current.name??"Current pet"));
            roster.AddRange(extraPets);
            // Stopping the last pet still needs a valid shutdown message.
            if(roster.Count==0) roster.Add(DesktopPetConfiguration.From(settings));
            settings.language=Localization.Language; settings.muteAll=muteAll; settings.showAttentionLabels=false; settings.pets=roster.ToArray(); settings.allowFighting=allowFighting;
            settings.scuffleFirst=scuffleFirst; settings.scuffleSecond=scuffleSecond; settings.scuffleRequest=scuffleRequest;
            return settings;
        }
        void ValidateScuffleSelection(DesktopPetConfiguration[] roster)
        {
            if(roster.Length<2) { scuffleFirst=scuffleSecond=null; return; }
            if(!System.Array.Exists(roster,p=>p.key==scuffleFirst)) scuffleFirst=roster[0].key;
            if(scuffleSecond==scuffleFirst || !System.Array.Exists(roster,p=>p.key==scuffleSecond))
                scuffleSecond=System.Array.Find(roster,p=>p.key!=scuffleFirst).key;
        }
        string ScuffleBlocker(bool running,bool paused)
        {
            if(PetCount<2) return "Add at least two pets in My pets first.";
            if(!running) return "Start the desktop pets first.";
            if(paused) return "Resume the pets first.";
            if(!allowFighting) return "Enable Allow fighting first.";
            if(string.IsNullOrEmpty(scuffleFirst) || string.IsNullOrEmpty(scuffleSecond) || scuffleFirst==scuffleSecond) return "Choose two different active pets.";
            return null;
        }
        bool RequestScuffle(bool running,bool paused)
        {
            ValidateScuffleSelection(DesktopConfiguration().pets);
            if(ScuffleBlocker(running,paused)!=null) return false;
            scuffleRequest++; nextSocialRead=0; return true;
        }
        void DrawFightingTest()
        {
            Divider();
            if(!Section(Localization.Text("Fighting test (debug)"),ref fightingTestOpen)) return;
            var roster=DesktopConfiguration().pets; ValidateScuffleSelection(roster);
            GUILayout.Label(Localization.Text("Choose two pets. Place them close together on the same surface, then release them."),theme.Small);
            if(PetCount>=2)
                for(int slot=0;slot<2;slot++)
                {
                    GUILayout.Label(Localization.Text(slot==0?"First pet":"Second pet"),theme.Small);
                    foreach(var pet in roster)
                    {
                        bool selected=pet.key==(slot==0?scuffleFirst:scuffleSecond);
                        string label=pet.name+" · "+Localization.Text(LizardSpecies.Find(pet.species).DisplayName)+" · "+pet.id;
                        if(theme.Button(label,selected?theme.Selected:GUI.skin.button))
                        { if(slot==0) scuffleFirst=pet.key; else scuffleSecond=pet.key; }
                    }
                }
            string blocker=ScuffleBlocker(desktop.Active,trayState.Paused);
            GUI.enabled=blocker==null;
            if(theme.Button(Localization.Text("Start a scuffle"),theme.Primary)) RequestScuffle(desktop.Active,trayState.Paused);
            GUI.enabled=true;
            if(blocker!=null) GUILayout.Label(Localization.Text(blocker),theme.Small);
            if(Time.unscaledTime>=nextSocialRead) { nextSocialRead=Time.unscaledTime+.2f; socialStatus=desktop.ReadSocialStatus(); }
            if(desktop.Active && socialStatus!=null && socialStatus.request==scuffleRequest && !string.IsNullOrEmpty(socialStatus.message))
                GUILayout.Label(Localization.Message(socialStatus.message),theme.Small);
            GUILayout.Label(Localization.Text("Grab either pet to stop. Wait for cooldown before trying again. This test does not reduce HP."),theme.Small);
        }
        void RemoveActivePet(string key)
        {
            if(key=="primary") primaryPresent=false; else extraPets.RemoveAll(p=>p.key==key);
            if(!primaryPresent && extraPets.Count==0) desktop.Stop();
            if(selectedPetKey==key) SelectLivePet(primaryPresent?"primary":extraPets.Count>0?extraPets[0].key:null);
        }
    }
}
