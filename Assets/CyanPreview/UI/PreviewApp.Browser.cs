using System;
using UnityEngine;

namespace CyanPreview
{
    public sealed partial class PreviewApp
    {
        enum PetPanel { Settings, Pets, Presets }
        PetPanel rightPanel;
        bool browsing, muteAll, bodyDetailsOpen, personalityOpen;
        string highlightedPreset, presetFilter="all", draftAppliedId;
        ReferenceBridge framedPreview;
        Bounds previewBounds;
        ReferenceBridge draftPreview;
        Vector2 settingsScroll, presetScroll;
        ReferenceBridge ShownPreview => browsing && draftPreview!=null ? draftPreview : selectionPreview??reference;
        bool DraftApplied => draftPreview!=null && addDraft!=null && draftAppliedId==addDraft.appearanceId && draftPreview.Species.Id==addDraft.species;

        void BeginBrowsing()
        {
            browsing=true; savePresetOpen=false; presetFeedback=null;
            if(addDraft==null) ChooseDraftSpecies(SelectedLivePet()?.species??"cyan");
            else if(draftPreview==null) ApplyDraftId();
            if(Ready) RefreshPreview();
        }
        void ShowPanel(PetPanel panel)
        {
            rightPanel=panel;
        }
        void ApplyDraftId()
        {
            if(context==null || addDraft==null) return;
            if(!ReferenceBridge.TryParseId(addDraft.appearanceId,out _,out _))
            { error=Localization.Text("Enter a whole-number seed or ID.spawner.number."); return; }
            ReferenceBridge candidate=null;
            try
            {
                candidate=context.CreatePet(addDraft.species); candidate.Generate(addDraft.appearanceId);
                candidate.Pose(phase,depth); candidate.Draw();
                var old=draftPreview; draftPreview=candidate; candidate=null; old?.Dispose();
                draftAppliedId=addDraft.appearanceId; error=null; depth=0; framedPreview=null;
                if(browsing) RefreshPreview();
            }
            catch(Exception e) { Fail(e); }
            finally { candidate?.Dispose(); }
        }
        bool LoadPresetPreview(string key)
        {
            var saved=presets?.Data.pets.Find(p=>p.key==key);
            if(saved==null || !Ready) return false;
            var previous=addDraft;
            addDraft=JsonUtility.FromJson<PetPreset>(JsonUtility.ToJson(saved));
            ApplyDraftId();
            if(!DraftApplied) { addDraft=previous; return false; }
            draftPresetKey=key; highlightedPreset=key; browsing=true;
            speciesSelectorOpen=false; savePresetOpen=false; presetFeedback=null; RefreshPreview(); return true;
        }
        bool CanAddPreview => Ready && browsing && DraftApplied && PetCount<DesktopSettings.MaximumPets && !string.IsNullOrWhiteSpace(addDraft.name);
        void AddPresetToPets(string key)
        {
            if(!Ready || PetCount>=DesktopSettings.MaximumPets) return;
            if(LoadPresetPreview(key)) AddDraftPet();
        }
        bool PresetMatches(PetPreset preset) => presetFilter=="all" || preset.species==presetFilter;
        void SaveDraftPreset(bool asNew)
        {
            if(presets==null || !DraftApplied) return;
            try
            {
                var next=presets.Data.Copy();
                var value=JsonUtility.FromJson<PetPreset>(JsonUtility.ToJson(addDraft));
                var index=next.pets.FindIndex(p=>p.key==draftPresetKey);
                if(asNew) { value.key=Guid.NewGuid().ToString("N"); next.pets.Add(value); }
                else
                {
                    if(index<0) throw new InvalidOperationException(Localization.Text("Save this lizard as a new preset first."));
                    value.key=draftPresetKey; next.pets[index]=value;
                }
                value.name=value.name.Trim(); next.Validate(); presets.Commit(next);
                draftPresetKey=value.key; presetFeedback=Localization.Text("Saved: ")+value.name; error=null;
            }
            catch(Exception e) { Fail(e); }
        }
        void FitPreview(float width,float height)
        {
            if(previewCamera==null || width<1 || height<1 || float.IsNaN(width) || float.IsNaN(height) || float.IsInfinity(width) || float.IsInfinity(height)) return;
            int w=Mathf.Clamp(Mathf.CeilToInt(width),32,2048), h=Mathf.Clamp(Mathf.CeilToInt(height),32,2048);
            if(previewTexture==null || previewTexture.width!=w || previewTexture.height!=h)
            {
                previewCamera.targetTexture=null;
                if(previewTexture!=null) { previewTexture.Release(); Destroy(previewTexture); }
                previewTexture=new RenderTexture(w,h,16,RenderTextureFormat.ARGB32) {name="Companion preview",filterMode=FilterMode.Bilinear};
                previewTexture.Create(); previewCamera.targetTexture=previewTexture;
            }
            previewCamera.aspect=width/height;
            // Keep the selection's framing fixed during animation, with room for feet and tail.
            previewCamera.orthographicSize=Mathf.Max(25,Mathf.Max(previewBounds.extents.y,previewBounds.extents.x/previewCamera.aspect)*1.3f+8);
            previewCamera.transform.position=new Vector3(previewBounds.center.x,previewBounds.center.y,-10);
        }
        void RenameLivePet(DesktopPetConfiguration pet,string name)
        {
            liveName=name;
            if(string.IsNullOrWhiteSpace(name)) return;
            if(pet.key=="primary") primaryName=name.Trim(); else pet.name=name.Trim();
        }
    }
}
