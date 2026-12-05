using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyanPreview
{
    public sealed partial class PreviewApp
    {
        string selectedPetKey="primary", liveId, liveName;
        ReferenceBridge selectionPreview;
        Vector2 petsScroll, speciesScroll;
        bool speciesSelectorOpen;
        bool savePresetOpen;
        PetPreset addDraft;
        string draftPresetKey;
        readonly Dictionary<string,string> livePresetKeys=new Dictionary<string,string>();
        int PetCount => (primaryPresent?1:0)+extraPets.Count;

        DesktopPetConfiguration SelectedLivePet()
        {
            if(selectedPetKey=="primary" && primaryPresent && Ready)
                return DesktopPetConfiguration.From(PrimaryConfiguration(),"primary",primaryName??presets?.Data.Current.name??"My lizard");
            return extraPets.Find(p=>p.key==selectedPetKey);
        }
        string primaryName, presetFeedback;
        void SelectLivePet(string key)
        {
            ReferenceBridge candidate=null;
            try
            {
                var config=key=="primary" && primaryPresent && Ready
                    ?DesktopPetConfiguration.From(PrimaryConfiguration(),"primary",primaryName??presets?.Data.Current.name??"My lizard")
                    :extraPets.Find(p=>p.key==key);
                if(config!=null && key!="primary")
                {
                    candidate=context.CreatePet(config.species); candidate.Generate(config.id);
                    candidate.Pose(phase,depth); candidate.Draw();
                }
                var old=selectionPreview; selectionPreview=candidate; candidate=null; old?.Dispose();
                selectedPetKey=config?.key; liveId=config?.id; liveName=config?.name;
                browsing=false; presetFeedback=null; depth=0; framedPreview=null;
                if(Ready) RefreshPreview();
            }
            catch(Exception e) { Fail(e); }
            finally { candidate?.Dispose(); }
        }
        void ApplyLiveControls(DesktopPetConfiguration pet)
        {
            if(pet.key!="primary") return;
            desktopScale=pet.scale; desktopRoam=pet.roam; desktopSounds=pet.sound;
            desktopClicks=pet.clickToExplore; desktopClimbingMode=pet.climbingMode;
        }
        void ApplyLiveId(DesktopPetConfiguration pet)
        {
            ReferenceBridge candidate=null;
            try
            {
                candidate=context.CreatePet(pet.species); candidate.Generate(liveId);
                candidate.Pose(phase,depth); candidate.Draw();
                if(pet.key=="primary")
                {
                    var old=reference; reference=candidate; candidate=null; old.Dispose();
                    id=appliedId=liveId;
                }
                else
                {
                    var old=selectionPreview; selectionPreview=candidate; candidate=null; old?.Dispose(); pet.id=liveId;
                }
                error=null; depth=0; framedPreview=null; RefreshPreview();
            }
            catch(Exception e) { Fail(e); }
            finally { candidate?.Dispose(); }
        }
        void SaveLivePreset(DesktopPetConfiguration pet,bool asNew)
        {
            try
            {
                var next=presets.Data.Copy();
                string key=livePresetKeys.TryGetValue(pet.key,out var mapped)?mapped:pet.key=="primary"?next.selected:null;
                var existing=next.pets.Find(p=>p.key==key);
                if(!asNew && existing==null) throw new InvalidOperationException(Localization.Text("Save this pet as a new preset first."));
                var value=PetPreset.Capture(pet.id,new CompanionPreferences {scale=pet.scale,sound=pet.sound,roam=pet.roam,
                    jumps=pet.jumps,clickToExplore=pet.clickToExplore,climbingMode=pet.climbingMode});
                value.species=pet.species; value.name=(liveName??"").Trim();
                if(asNew) next.pets.Add(value);
                else { value.key=existing.key; next.pets[next.pets.IndexOf(existing)]=value; }
                // Preserve the startup selection when saving another live pet.
                presets.Commit(next); livePresetKeys[pet.key]=value.key;
                if(pet.key=="primary") primaryName=value.name; else pet.name=value.name;
                presetFeedback=Localization.Text("Saved: ")+value.name; error=null;
            }
            catch(Exception e) { Fail(e); }
        }
        void ChooseDraftSpecies(string species)
        {
            LizardSpecies.Find(species);
            speciesSelectorOpen=false;
            if(addDraft!=null && addDraft.species==species) return;
            addDraft=PetPreset.Capture("12345",new CompanionPreferences());
            addDraft.species=species; addDraft.name="My "+species; draftPresetKey=null;
            if(context!=null) ApplyDraftId();
        }
        void AddDraftPet()
        {
            if(!Ready || PetCount>=DesktopSettings.MaximumPets || addDraft==null) return;
            ReferenceBridge candidate=null;
            try
            {
                addDraft.Validate();
                candidate=context.CreatePet(addDraft.species); candidate.Generate(addDraft.appearanceId);
                candidate.Pose(phase,depth); candidate.Draw();
                var added=DesktopPetConfiguration.From(addDraft); added.Validate();
                extraPets.Add(added);
                if(draftPresetKey!=null) livePresetKeys[added.key]=draftPresetKey;
                var old=selectionPreview; selectionPreview=candidate; candidate=null; old?.Dispose();
                selectedPetKey=added.key; liveId=added.id; liveName=added.name;
                browsing=false; rightPanel=PetPanel.Pets; petsScroll=new Vector2(0,float.MaxValue); error=null; depth=0; framedPreview=null; RefreshPreview();
            }
            catch(Exception e) { Fail(e); }
            finally { candidate?.Dispose(); }
        }
        static float SpeciesListHeight(int count) => Mathf.Clamp(count*50+8,58,180);
    }
}
