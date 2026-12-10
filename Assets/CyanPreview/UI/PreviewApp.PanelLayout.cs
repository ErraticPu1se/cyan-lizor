using System;
using UnityEngine;

namespace CyanPreview
{
    public sealed partial class PreviewApp
    {
        bool applicationSettings, installationOpen, setupAdvanced;
        bool qqGroupCopied;
        const string AuthorQqGroup="820706478";
        const float HeaderHeight=80;
        Vector2 pageScroll;
        float contentWidth, editorWidth, sidebarWidth;
        bool narrowContent => contentWidth<520;
        void DrawPanel()
        {
            float scale=Mathf.Clamp(Screen.dpi/96f,1,2);
            var matrix=GUI.matrix; GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            try
            {
                var shell=WindowBounds(Screen.width/scale,Screen.height/scale);
                var bounds=PanelBounds(Screen.width/scale,Screen.height/scale);
                contentWidth=Mathf.Max(1,bounds.width-20);
                float footerHeight=FooterHeight(shell.width);
                GUILayout.BeginArea(new Rect(shell.x,shell.y,shell.width,HeaderHeight));
                DrawHeader(shell.width);
                GUILayout.EndArea();
                GUI.DrawTexture(new Rect(shell.x,shell.y+HeaderHeight-1,shell.width,1),Texture2D.whiteTexture,ScaleMode.StretchToFill,false,0,PanelTheme.DividerColor,0,0);
                // App bars stay at the window edges; the operating workspace centres independently.
                GUILayout.BeginArea(bounds);
                pageScroll=GUILayout.BeginScrollView(pageScroll,false,false,GUIStyle.none,GUI.skin.verticalScrollbar);
                GUILayout.BeginVertical(GUILayout.Width(contentWidth));
                if(applicationSettings) { DrawMessages(contentWidth); DrawApplicationSettings(); }
                else if(!Ready || installationOpen)
                {
                    GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace();
                    float setupWidth=Mathf.Min(640,contentWidth);
                    GUILayout.BeginVertical(GUILayout.Width(setupWidth));
                    GUILayout.Space(16); DrawMessages(setupWidth); DrawSetup();
                    if(Ready && theme.Button(Localization.Text("Back to pets"))) installationOpen=false;
                    DrawStartBlocker(setupWidth);
                    GUILayout.EndVertical(); GUILayout.FlexibleSpace(); GUILayout.EndHorizontal();
                }
                else { DrawMessages(contentWidth); DrawPetWorkspace(bounds.height); DrawStartBlocker(contentWidth); }
                GUILayout.Space(16);
                GUILayout.EndVertical(); GUILayout.EndScrollView(); GUILayout.EndArea();
                GUILayout.BeginArea(new Rect(shell.x,shell.yMax-footerHeight,shell.width,footerHeight));
                DrawReleaseFooter(shell.width); GUILayout.EndArea();
            }
            finally { GUI.enabled=true; GUI.matrix=matrix; }
        }
        internal static Rect WindowBounds(float width,float height)
        {
            float margin=Mathf.Clamp(width*.025f,12,32);
            return new Rect(margin,16,Mathf.Max(1,width-2*margin),Mathf.Max(1,height-32));
        }
        static float FooterHeight(float width) => width<620?108:72;
        internal static Rect PanelBounds(float width,float height)
        {
            var shell=WindowBounds(width,height);
            float availableHeight=Mathf.Max(1,shell.height-HeaderHeight-FooterHeight(shell.width));
            float gap=Mathf.Clamp((availableHeight-1)/2,0,16);
            float panelWidth=Mathf.Min(1440,shell.width);
            float panelHeight=Mathf.Min(880,availableHeight-2*gap);
            return new Rect(Mathf.Round((width-panelWidth)/2),Mathf.Round(shell.y+HeaderHeight+(availableHeight-panelHeight)/2),panelWidth,panelHeight);
        }
        internal static float PreviewHeight(float width,float availableHeight,float extraControlsHeight)
        {
            // Reserve the editor fields and actions before giving remaining height to the preview.
            return Mathf.Clamp(Mathf.Min(width*.58f,availableHeight-340-extraControlsHeight),160,520);
        }
        void DrawHeader(float width)
        {
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.Width(Mathf.Max(80,width-128)));
            GUILayout.Label("LIZOR",theme.Title);
            GUILayout.Label(Application.version,theme.Small,GUILayout.Width(Mathf.Max(80,width-128)));
            GUILayout.EndVertical(); GUILayout.FlexibleSpace();
            if(theme.Button(Localization.Text("Settings"),applicationSettings?theme.Selected:theme.Quiet,GUILayout.Width(112)))
            { applicationSettings=!applicationSettings; pageScroll=Vector2.zero; GUI.FocusControl(null); }
            GUILayout.Space(4);
            GUILayout.EndHorizontal();
        }
        void DrawPetWorkspace(float height)
        {
            bool columns=contentWidth>=880;
            sidebarWidth=columns?Mathf.Clamp(contentWidth*.36f,340,460):contentWidth;
            editorWidth=columns?contentWidth-sidebarWidth-28:contentWidth;
            if(columns) GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.Width(editorWidth));
            DrawPreviewEditor(height); GUILayout.EndVertical();
            if(columns) GUILayout.Space(28); else Divider();
            GUILayout.BeginVertical(GUILayout.Width(sidebarWidth));
            GUILayout.BeginHorizontal();
            if(theme.Button(Localization.Text("Pet settings"),rightPanel==PetPanel.Settings?theme.Selected:theme.Quiet)) ShowPanel(PetPanel.Settings);
            if(theme.Button(Localization.Text("My pets"),rightPanel==PetPanel.Pets?theme.Selected:theme.Quiet)) ShowPanel(PetPanel.Pets);
            if(theme.Button(Localization.Text("Presets"),rightPanel==PetPanel.Presets?theme.Selected:theme.Quiet)) ShowPanel(PetPanel.Presets);
            GUILayout.EndHorizontal(); GUILayout.Space(12);
            if(rightPanel==PetPanel.Settings) DrawSettings();
            else if(rightPanel==PetPanel.Pets) DrawPetRoster(); else DrawPresetDrawer();
            GUILayout.EndVertical();
            if(columns) GUILayout.EndHorizontal();
        }
        void DrawApplicationSettings()
        {
            bool columns=contentWidth>=880;
            float sectionWidth=columns?(contentWidth-48)/2:contentWidth;
            if(columns) GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.Width(columns?(contentWidth-48)/2:contentWidth));
            GUILayout.Label(Localization.Text("Settings"),theme.PageTitle);
            GUILayout.Space(16); GUILayout.Label(Localization.Text("Language"),theme.Heading); GUILayout.BeginHorizontal();
            if(theme.Button("English",Localization.Language=="en"?theme.Selected:GUI.skin.button)) Localization.Select("en");
            if(theme.Button("简体中文",Localization.Language=="zh-CN"?theme.Selected:GUI.skin.button)) Localization.Select("zh-CN");
            GUILayout.EndHorizontal();
            DrawGlobalControls(); Divider();
            if(theme.Button(Localization.Text("Manage installation"))) { installationOpen=true; applicationSettings=false; }
            GUILayout.EndVertical();
            if(columns) GUILayout.Space(48); else Divider();
            GUILayout.BeginVertical(GUILayout.Width(columns?(contentWidth-48)/2:contentWidth));
            GUILayout.Label(Localization.Text("About Lizor"),theme.PageTitle);
            GUILayout.Label("Lizor "+Application.version,theme.Small); GUILayout.Space(16);
            WrappedLabel(Localization.Text("Cyan and White pets, independent previews, and explicit preset saving."),GUI.skin.label,sectionWidth); GUILayout.Space(12);
            GUILayout.Label(Localization.Text("Developed by Cris.")); GUILayout.Space(8);
            WrappedLabel(Localization.Text("Author QQ group: ")+AuthorQqGroup,GUI.skin.label,sectionWidth);
            if(theme.Button(Localization.Text(qqGroupCopied?"Group number copied":"Copy group number"),theme.Quiet,GUILayout.MaxWidth(220)))
            { GUIUtility.systemCopyBuffer=AuthorQqGroup; qqGroupCopied=true; }
            GUILayout.Space(8);
            if(!narrowContent) GUILayout.BeginHorizontal();
            if(theme.Button(Localization.Text("Author profile"),theme.Quiet)) Application.OpenURL("https://github.com/ErraticPu1se");
            if(theme.Button(Localization.Text("Report a problem"),theme.Quiet)) Application.OpenURL("https://github.com/ErraticPu1se/cyan-lizor/issues");
            if(!narrowContent) GUILayout.EndHorizontal();
            Divider();
            WrappedLabel(Localization.Text("Unofficial fan project. Rain World belongs to Videocult and Akupara Games."),theme.Small,sectionWidth);
            WrappedLabel(Localization.Text("Lizor source: Apache-2.0. Game assets are prepared locally from your installation."),theme.Small,sectionWidth);
            WrappedLabel(Localization.Text("Pixel font: Fusion Pixel (SIL OFL 1.1). Notices are included with the app."),theme.Small,sectionWidth);
            GUILayout.EndVertical(); if(columns) GUILayout.EndHorizontal();
            GUILayout.Space(24);
            if(theme.Button(Localization.Text("Back to pets"),GUILayout.MaxWidth(220))) { applicationSettings=false; pageScroll=Vector2.zero; }
        }
        void DrawStartBlocker(float width)
        {
            if(desktop.Active || StartBlocker==null) return;
            GUILayout.Space(12); WrappedLabel(Localization.Message(StartBlocker),theme.Small,width);
        }
        void DrawMessages(float width)
        {
            if(!string.IsNullOrEmpty(error))
            {
                WrappedLabel(Localization.Message(error),theme.Error,width);
                if(theme.Button(Localization.Text("Dismiss"),theme.Quiet,GUILayout.MaxWidth(120))) error=null;
            }
            foreach(var warning in new[]{preferenceWarning,presetWarning,trayWarning})
                if(!string.IsNullOrEmpty(warning)) WrappedLabel(Localization.Message(warning),theme.Small,width);
        }
        void WrappedLabel(string text,GUIStyle style,float width)
        {
            var content=new GUIContent(text);
            float available=Mathf.Max(1,width-style.margin.horizontal);
            GUILayout.Label(content,style,GUILayout.Width(available),GUILayout.Height(style.CalcHeight(content,available)+4));
        }
        void DrawPreviewEditor(float height)
        {
            var pet=SelectedLivePet();
            if(!browsing && pet==null)
            { GUILayout.Label(Localization.Text("No pet selected."),theme.Heading); if(theme.Button(Localization.Text("Browse new lizard"))) BeginBrowsing(); return; }
            if(browsing) { GUILayout.Label(Localization.Text("Preview"),theme.PageTitle); DrawSpeciesSelector(); }
            else WrappedLabel(pet.name,theme.PageTitle,editorWidth);
            GUILayout.Space(8);
            float extraControlsHeight=(browsing?58:0)+(savePresetOpen?56:0);
            var hero=GUILayoutUtility.GetRect(100,PreviewHeight(editorWidth,height,extraControlsHeight),GUILayout.ExpandWidth(true));
            GUI.Box(hero,GUIContent.none,theme.Card);
            var image=new Rect(hero.x+2,hero.y+2,hero.width-4,hero.height-4);
            if(Event.current.type==EventType.Repaint) FitPreview(image.width,image.height);
            if(previewTexture!=null) GUI.DrawTexture(image,previewTexture,ScaleMode.StretchToFill,false);
            GUILayout.Space(8);
            GUILayout.BeginHorizontal(); GUILayout.Label(Localization.Text("View angle"),theme.Small,GUILayout.Width(editorWidth<400?72:100));
            float next=GUILayout.HorizontalSlider(depth,-.95f,.95f);
            if(theme.Button(Localization.Text("Overhead"),theme.Quiet,GUILayout.Width(96))) next=0;
            if(next!=depth) { depth=next; RefreshPreview(); }
            GUILayout.EndHorizontal(); GUILayout.Space(10);
            if(browsing)
            {
                GUILayout.Label(Localization.Text("Appearance ID"),theme.Small); GUILayout.BeginHorizontal();
                addDraft.appearanceId=GUILayout.TextField(addDraft.appearanceId,64,GUILayout.MinWidth(0),GUILayout.MinHeight(40));
                GUI.enabled=ReferenceBridge.TryParseId(addDraft.appearanceId,out _,out _);
                if(theme.Button(Localization.Text("Apply ID"),GUILayout.Width(100))) ApplyDraftId();
                GUI.enabled=true; GUILayout.EndHorizontal();
                GUILayout.Label(Localization.Text("Name"),theme.Small);
                addDraft.name=GUILayout.TextField(addDraft.name,40,GUILayout.MinWidth(0),GUILayout.MinHeight(40));
            }
            else
            {
                if(liveId==null) liveId=pet.id; if(liveName==null) liveName=pet.name;
                GUILayout.Label(Localization.Text("Appearance ID"),theme.Small); GUILayout.BeginHorizontal();
                liveId=GUILayout.TextField(liveId,64,GUILayout.MinWidth(0),GUILayout.MinHeight(40));
                GUI.enabled=ReferenceBridge.TryParseId(liveId,out _,out _);
                if(theme.Button(Localization.Text("Apply ID"),GUILayout.Width(100))) ApplyLiveId(pet);
                GUI.enabled=true; GUILayout.EndHorizontal();
                GUILayout.Label(Localization.Text("Name"),theme.Small);
                string name=GUILayout.TextField(liveName,40,GUILayout.MinWidth(0),GUILayout.MinHeight(40));
                if(name!=liveName) RenameLivePet(pet,name);
            }
            GUILayout.Space(12); if(editorWidth>=400) GUILayout.BeginHorizontal();
            GUI.enabled=presets!=null && (!browsing || DraftApplied);
            if(theme.Button(Localization.Text("Save preset"),theme.Quiet)) savePresetOpen=!savePresetOpen;
            GUI.enabled=!browsing || CanAddPreview;
            if(theme.Button(browsing?Localization.Text("Add to My pets"):Localization.Text("Browse new lizard"),browsing?theme.Primary:GUI.skin.button,GUILayout.MinHeight(42)))
            { if(browsing) AddDraftPet(); else BeginBrowsing(); }
            GUI.enabled=true; if(editorWidth>=400) GUILayout.EndHorizontal();
            if(browsing && PetCount>=DesktopSettings.MaximumPets) GUILayout.Label(Localization.Text("Three pets maximum. Remove one in My pets to add another."),theme.Small);
            else if(browsing && !DraftApplied) GUILayout.Label(Localization.Text("Apply the ID to preview it before adding."),theme.Small);
            if(savePresetOpen) DrawSaveChoices(pet);
            if(!string.IsNullOrEmpty(presetFeedback)) GUILayout.Label(Localization.Message(presetFeedback),theme.Small);
        }
        void DrawSaveChoices(DesktopPetConfiguration pet)
        {
            GUILayout.BeginHorizontal();
            if(theme.Button(Localization.Text("Save as new"))) { if(browsing) SaveDraftPreset(true); else SaveLivePreset(pet,true); }
            string linked=browsing?draftPresetKey:livePresetKeys.TryGetValue(pet.key,out var key)?key:pet.key=="primary"?presets.Data.selected:null;
            GUI.enabled=presets.Data.pets.Exists(p=>p.key==linked);
            if(theme.Button(Localization.Text("Update preset"))) { if(browsing) SaveDraftPreset(false); else SaveLivePreset(pet,false); }
            GUI.enabled=true; GUILayout.EndHorizontal();
        }
        void DrawSettings()
        {
            var pet=browsing && addDraft!=null?DesktopPetConfiguration.From(addDraft):SelectedLivePet();
            if(pet==null) { GUILayout.Label(Localization.Text("Choose a pet to edit its settings."),theme.Small); return; }
            GUILayout.BeginHorizontal(); GUILayout.Label(Localization.Text("Desktop size"),theme.Heading,GUILayout.Width(sidebarWidth-76));
            GUILayout.Label(pet.scale.ToString("0.00")+"×",theme.Small,GUILayout.Width(68)); GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            string[] labels={Localization.Text("Small"),Localization.Text("Medium"),Localization.Text("Large"),Localization.Text("XL")}; float[] sizes={1,1.2f,1.5f,2};
            for(int i=0;i<sizes.Length;i++) if(theme.Button(labels[i],Mathf.Approximately(pet.scale,sizes[i])?theme.Selected:theme.Quiet)) pet.scale=sizes[i];
            GUILayout.EndHorizontal(); pet.scale=GUILayout.HorizontalSlider(pet.scale,.5f,2);
            Divider(); GUILayout.Label(Localization.Text("Behaviour"),theme.Heading);
            ToggleRow(Localization.Text("Roam independently"),ref pet.roam); ToggleRow(Localization.Text("Explore where I click"),ref pet.clickToExplore);
            Divider(); GUILayout.Label(Localization.Text("Climbing"),theme.Heading); if(sidebarWidth>=360) GUILayout.BeginHorizontal();
            if(theme.Button(Localization.Text("Edges only"),pet.climbingMode==ClimbingMode.EdgesOnly?theme.Selected:GUI.skin.button)) pet.climbingMode=ClimbingMode.EdgesOnly;
            if(theme.Button(Localization.Text("Edges + backgrounds"),pet.climbingMode==ClimbingMode.EdgesAndBackgrounds?theme.Selected:GUI.skin.button)) pet.climbingMode=ClimbingMode.EdgesAndBackgrounds;
            if(sidebarWidth>=360) GUILayout.EndHorizontal(); Divider(); ToggleRow(Localization.Text("Sound"),ref pet.sound);
            GUI.enabled=!browsing && desktop.Active && pet.sound && !muteAll && !trayState.Paused;
            if(theme.Button(Localization.Text("Play sample call"),theme.Quiet)) { vocalizePetKey=pet.key; desktopVocalizeRequest++; }
            GUI.enabled=true;
            if(browsing)
            {
                addDraft.scale=pet.scale; addDraft.roam=pet.roam; addDraft.sound=pet.sound;
                addDraft.clickToExplore=pet.clickToExplore; addDraft.climbingMode=pet.climbingMode;
            }
            else ApplyLiveControls(pet);
            Divider();
            if(Section(Localization.Text("Advanced"),ref advancedOpen))
            {
                if(Section(Localization.Text("Body specifications"),ref bodyDetailsOpen)) GUILayout.Label(ShownPreview?.Summary??"",theme.Small);
                if(Section(Localization.Text("Personality"),ref personalityOpen)) GUILayout.Label(ShownPreview?.Personality.ToString()??"",theme.Small);
                ToggleRow(Localization.Text("Animated preview"),ref animate);
                GUI.enabled=Ready;
                if(theme.Button(Localization.Text("Save comparison"),theme.Quiet)) StartCoroutine(Capture());
                GUI.enabled=true;
            }
        }
        void DrawSpeciesSelector()
        {
            if(addDraft==null) ChooseDraftSpecies("cyan");
            if(theme.Button(Localization.Text("Species: ")+Localization.Text(LizardSpecies.Find(addDraft.species).DisplayName)+(speciesSelectorOpen?"  ▴":"  ▾"),GUILayout.MinHeight(42))) speciesSelectorOpen=!speciesSelectorOpen;
            if(!speciesSelectorOpen) return;
            speciesScroll=GUILayout.BeginScrollView(speciesScroll,false,false,GUIStyle.none,GUI.skin.verticalScrollbar,GUILayout.Height(SpeciesListHeight(LizardSpecies.AvailableIds.Length)));
            foreach(var species in LizardSpecies.AvailableIds)
                if(theme.Button(Localization.Text(LizardSpecies.Find(species).DisplayName),addDraft.species==species?theme.Selected:GUI.skin.button,GUILayout.MinHeight(42))) ChooseDraftSpecies(species);
            GUILayout.EndScrollView();
        }
        void DrawPetRoster()
        {
            GUILayout.Label(Localization.Text("My pets")+"  "+PetCount+" / "+DesktopSettings.MaximumPets,theme.Heading);
            GUILayout.Space(8);
            if(Ready && primaryPresent) DrawPetRow(DesktopPetConfiguration.From(PrimaryConfiguration(),"primary",primaryName??presets?.Data.Current.name??"My lizard"));
            foreach(var pet in extraPets.ToArray()) DrawPetRow(pet);
            if(PetCount==0) GUILayout.Label(Localization.Text("No pets added."),theme.Small);
            GUILayout.Space(12); GUI.enabled=Ready;
            if(theme.Button(Localization.Text("Add from presets"),GUILayout.MinHeight(42))) ShowPanel(PetPanel.Presets);
            if(browsing)
            {
                GUI.enabled=CanAddPreview;
                if(theme.Button(Localization.Text("Add current preview"),theme.Primary,GUILayout.MinHeight(42))) AddDraftPet();
            }
            GUI.enabled=Ready;
            if(theme.Button(Localization.Text("Browse new lizard"),GUILayout.MinHeight(42))) BeginBrowsing();
            if(PetCount>=DesktopSettings.MaximumPets) GUILayout.Label(Localization.Text("Three pets maximum. Remove one to add another."),theme.Small);
            GUI.enabled=true;
        }
        void DrawPetRow(DesktopPetConfiguration pet)
        {
            GUILayout.BeginHorizontal();
            string state=desktop.Active?(trayState.Paused?Localization.Text("Paused"):Localization.Text("Running")):Localization.Text("Stopped");
            string label=pet.name+"\n"+Localization.Text(LizardSpecies.Find(pet.species).DisplayName)+" · "+pet.id+"\n"+state;
            var style=!browsing && pet.key==selectedPetKey?theme.Selected:GUI.skin.button;
            float width=Mathf.Max(1,sidebarWidth-88);
            float height=Mathf.Max(88,style.CalcHeight(new GUIContent(label),width)+8);
            if(theme.Button(label,style,GUILayout.Width(width),GUILayout.Height(height))) SelectLivePet(pet.key);
            if(theme.Button(Localization.Text("Remove"),theme.Quiet,GUILayout.Width(80),GUILayout.Height(height))) RemoveActivePet(pet.key);
            GUILayout.EndHorizontal();
        }
        Vector2 presetFilterScroll;
        void DrawPresetDrawer()
        {
            // The preset filter is independent of the species currently being previewed.
            string filterLabel=Localization.Text("Filter");
            float filterLabelWidth=Mathf.Max(64,GUI.skin.label.CalcSize(new GUIContent(filterLabel)).x+12);
            var row=GUILayoutUtility.GetRect(sidebarWidth,62,GUILayout.Width(sidebarWidth),GUILayout.Height(62));
            GUI.Label(new Rect(row.x,row.y,filterLabelWidth,44),filterLabel);
            var filters=new string[LizardSpecies.AvailableIds.Length+1]; filters[0]="all"; Array.Copy(LizardSpecies.AvailableIds,0,filters,1,filters.Length-1);
            var labels=new string[filters.Length]; var widths=new float[filters.Length]; float total=0;
            for(int i=0;i<filters.Length;i++)
            {
                labels[i]=filters[i]=="all"?Localization.Text("All"):Localization.Text(LizardSpecies.Find(filters[i]).DisplayName);
                widths[i]=Mathf.Max(72,GUI.skin.button.CalcSize(new GUIContent(labels[i])).x+16); total+=widths[i]+4;
            }
            var viewport=new Rect(row.x+filterLabelWidth+4,row.y,Mathf.Max(64,row.width-filterLabelWidth-4),62);
            presetFilterScroll=GUI.BeginScrollView(viewport,presetFilterScroll,new Rect(0,0,total,46),true,false,GUI.skin.horizontalScrollbar,GUIStyle.none);
            float x=0;
            for(int i=0;i<filters.Length;i++)
            {
                var style=presetFilter==filters[i]?theme.Selected:GUI.skin.button;
                if(theme.Button(new Rect(x+2,2,widths[i],42),labels[i],style))
                { presetFilter=filters[i]; highlightedPreset=null; }
                x+=widths[i]+4;
            }
            GUI.EndScrollView();
            GUILayout.Space(8);
            bool any=false;
            if(presets!=null) foreach(var preset in presets.Data.pets)
            {
                if(!PresetMatches(preset)) continue; any=true;
                GUILayout.BeginHorizontal();
                string label=preset.name+"\n"+Localization.Text(LizardSpecies.Find(preset.species).DisplayName)+" · "+preset.appearanceId;
                var style=highlightedPreset==preset.key?theme.Selected:GUI.skin.button;
                float width=Mathf.Max(1,sidebarWidth-68);
                float height=Mathf.Max(72,style.CalcHeight(new GUIContent(label),width)+8);
                if(theme.Button(label,style,GUILayout.Width(width),GUILayout.Height(height))) LoadPresetPreview(preset.key);
                GUI.enabled=Ready && PetCount<DesktopSettings.MaximumPets;
                if(theme.Button(Localization.Text("Add"),GUILayout.Width(60),GUILayout.Height(height))) AddPresetToPets(preset.key);
                GUI.enabled=true; GUILayout.EndHorizontal();
            }
            if(!any) GUILayout.Label(Localization.Text("No saved presets for this species."),theme.Small);

        }
        void DrawGlobalControls()
        {
            Divider(); GUILayout.Label(Localization.Text("All pets"),theme.Heading);
            ToggleRow(Localization.Text("Mute all sounds"),ref muteAll); ToggleRow(Localization.Text("Allow fighting"),ref allowFighting);
        }
        void Divider()
        {
            GUILayout.Space(9); var line=GUILayoutUtility.GetRect(1,1,GUILayout.ExpandWidth(true));
            GUI.DrawTexture(line,Texture2D.whiteTexture,ScaleMode.StretchToFill,false,0,PanelTheme.DividerColor,0,0); GUILayout.Space(9);
        }
        void DrawReleaseFooter(float width)
        {
            Divider();
            bool stacked=width<620;
            if(!stacked) GUILayout.BeginHorizontal();
            string state=desktop.Active?(trayState.Paused?"Paused":"Running"):"Stopped";
            GUILayout.Label(Localization.Text(state)+"  ·  "+Localization.Text("My pets")+" "+PetCount+" / "+DesktopSettings.MaximumPets,theme.Small,GUILayout.Width(stacked?width:width-360),GUILayout.MinHeight(28));
            if(stacked) GUILayout.BeginHorizontal(); else GUILayout.FlexibleSpace();
            float buttonWidth=stacked?(width-12)/3:112;
            GUI.enabled=desktop.Active || (Ready && PetCount>0 && StartBlocker==null);
            if(theme.Button(desktop.Active?Localization.Text("Stop"):Localization.Text("Start"),theme.Primary,GUILayout.Width(buttonWidth),GUILayout.Height(42)))
            { if(desktop.Active) desktop.Stop(); else try { desktop.Start(DesktopConfiguration()); } catch(Exception e) { Fail(e); } }
            GUI.enabled=desktop.Active;
            if(theme.Button(trayState.Paused?Localization.Text("Resume"):Localization.Text("Pause"),GUILayout.Width(buttonWidth),GUILayout.Height(42))) trayState.TogglePause(desktop.Active);
            GUI.enabled=!Application.isEditor;
            if(theme.Button(Localization.Text("Quit"),theme.Quiet,GUILayout.Width(buttonWidth),GUILayout.Height(42))) QuitApp();
            GUI.enabled=true; GUILayout.EndHorizontal();
        }
    }
}
