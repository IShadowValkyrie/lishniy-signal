using System.Collections;
using System.Collections.Generic;
using Signal.Core;
using Signal.Audio;
using Signal.Persistence;
using Signal.Communications;
using UnityEngine;

namespace Signal.Room
{
    public sealed class StationRoom : MonoBehaviour
    {
        public bool Powered { get; private set; }
        public Camera WorldCamera { get; private set; }
        private StationDirector app;
        private StationCameraRig rig;
        private bool lampOn = true, monitorsOn, exteriorOn = true, receiverOn = true;
        private Light deskLight, exteriorLight;
        private Light warmBounce;
        private Light[] screenSpill;
        private float[] screenSpillIntensity;
        private Renderer lampHaze;
        private float deskIntensity, exteriorIntensity, bounceIntensity;
        private StationToggleVisual[] switches;
        private readonly List<Renderer> screenTexts = new List<Renderer>();
        private readonly List<Renderer> screenLeds = new List<Renderer>();
        private Renderer lampBulb, lampLiner;
        private MaterialPropertyBlock lampProperties, ledProperties;
        private readonly List<Material> screenMaterials = new List<Material>();
        private readonly List<Object> ownedAssets = new List<Object>();
        private StationInteractable hovered;
        private float powerBlend;
        private bool journalFocused;
        private bool visualStateDirty = true;
        private float previousPowerBlend = -1;
        private static readonly int PowerId = Shader.PropertyToID("_Power");
        public ExpeditionJournal Journal { get; private set; }
        public JournalDrawing Drawing { get; private set; }
        public TransmissionLog Communications { get; } = new TransmissionLog();
        public string CurrentFocus { get; private set; } = "desk";
        public void SetReceiverPower(bool enabled)
        {
            receiverOn=enabled;
            app.Sound.SetReceiver(enabled);
            Radio?.SetReceiverPower(enabled);
        }
        public bool ReceiverOn => receiverOn;
        public bool MonitorsOn => monitorsOn;
        public bool DialogueReceiving => monitorsOn && receiverOn && Radio.OnGroupFrequency;
        public DeskMusicPlayer MusicPlayer { get; private set; }
        public StationRadioDisplay Radio { get; private set; }
        public StationNightSky NightSky { get; private set; }
        public StationSignalDisplay Signals { get; private set; }

        public void Initialize(StationDirector director)
        {
            app = director;
            if (transform.Find("Architecture") == null) StationRoomFactory.Build(transform, director.Settings, ownedAssets);
            else StationLighting.Configure(transform,director.Settings);
            ArticulatedDeskLamp.Prepare(transform,ownedAssets);
            StationMonitorHousing.Prepare(transform,ownedAssets);
            var instruments=transform.Find("Instruments");
            if(instruments.Find("Desk CD player")==null)
            {
                var player=Resources.Load<GameObject>("Props/DeskCdPlayer");
                if(player!=null)Instantiate(player,instruments,false).name="Desk CD player";
            }
            DeskDrawers.Prepare(transform,ownedAssets);
            foreach(var drawer in GetComponentsInChildren<StationDrawer>())drawer.Initialize(director);
            var cdPlayer=instruments.Find("Desk CD player");
            if(cdPlayer!=null)
            {
                MusicPlayer=cdPlayer.gameObject.AddComponent<DeskMusicPlayer>();
                MusicPlayer.Initialize(director,this);
            }
            WorldCamera = GetComponentInChildren<Camera>();
            rig = WorldCamera.GetComponent<StationCameraRig>();
            rig.Initialize(director);
            Journal=GetComponentInChildren<ExpeditionJournal>();Journal.Initialize();Journal.SecretOpened+=DiscoverConsultant;
            WorldCamera.fieldOfView = director.Settings.fieldOfView;
            deskLight = transform.Find("Lighting/Desk lamp light").GetComponent<Light>();
            exteriorLight = transform.Find("Lighting/Exterior lamp light").GetComponent<Light>();
            var lighting=transform.Find("Lighting");
            string[] spillNames={"Map screen spill","CRT bounce","Audit screen spill"};
            screenSpill=new Light[spillNames.Length];
            screenSpillIntensity=new float[spillNames.Length];
            for(int i=0;i<spillNames.Length;i++)
            {
                screenSpill[i]=lighting.Find(spillNames[i]).GetComponent<Light>();
                screenSpillIntensity[i]=screenSpill[i].intensity;
            }
            lampHaze=StationLighting.AddHaze(transform,deskLight,WorldCamera,ownedAssets);
            warmBounce = transform.Find("Lighting/Warm desk bounce").GetComponent<Light>();
            deskIntensity=deskLight.intensity;exteriorIntensity=exteriorLight.intensity;
            bounceIntensity=warmBounce.intensity;
            switches = GetComponentsInChildren<StationToggleVisual>();
            CommunicationsTerminal.Prepare(this);
            RoomInspectionDetails.Prepare(this);
            MonitorNote.Prepare(transform);
            RestrictedRoomDetails.Prepare(transform,ownedAssets);
            StationWallShelves.Prepare(transform,ownedAssets);
            StationMemoryProps.Prepare(transform,ownedAssets);
            gameObject.AddComponent<CipherNoteInDrawer>().Initialize(director,ownedAssets);
            RoomPowerWiring.Prepare(transform,ownedAssets);
            RoomInteractionGeometry.Prepare(transform);
            // UI Toolkit draws separately; world cameras must not render UI or diagnostics.
            WorldCamera.cullingMask &= ~((1 << 5) | (1 << 31));
            foreach (var label in GetComponentsInChildren<TextMesh>())
                if (label.name == "Screen heading" || label.name == "Screen footer" || label.name == "Map node number" || label.name == "Channel index" || label.name == "Audit shortcut" || label.name == "Base annotation") screenTexts.Add(label.GetComponent<Renderer>());
            var channelIndices = new List<TextMesh>();
            foreach(var label in GetComponentsInChildren<TextMesh>())if(label.name=="Channel index")channelIndices.Add(label);
            channelIndices.Sort((a,b)=>b.transform.localPosition.y.CompareTo(a.transform.localPosition.y));
            for(int i=0;i<channelIndices.Count;i++)channelIndices[i].text=(i+1).ToString("00");
            foreach (var renderer in GetComponentsInChildren<Renderer>())
            {
                if (renderer.name == "Power LED") screenLeds.Add(renderer);
                if (renderer.name == "Lamp bulb") lampBulb = renderer;
                if (renderer.name == "Warm lamp reflector") lampLiner = renderer;
            }
            lampProperties = new MaterialPropertyBlock(); ledProperties = new MaterialPropertyBlock();
            foreach (var marker in GetComponentsInChildren<MonitorSurface>())
            {
                var material = new Material(marker.GetComponent<Renderer>().sharedMaterial);
                marker.GetComponent<Renderer>().sharedMaterial = material;
                screenMaterials.Add(material); ownedAssets.Add(material);
                material.SetFloat("_Power", 0);
                // Font atlas UVs describe glyphs, so derive the glass Y coordinate from world position.
                var bounds=marker.GetComponent<MeshFilter>().sharedMesh.bounds;
                var screenY=marker.transform.worldToLocalMatrix.GetRow(1)/bounds.size.y;
                screenY.w-=bounds.center.y/bounds.size.y;
                var fonts=new Dictionary<Material,Material>();
                foreach(var label in screenTexts)
                {
                    if(!label.transform.IsChildOf(marker.transform.parent))continue;
                    var source=label.sharedMaterial;
                    if(!fonts.TryGetValue(source,out var font))
                    {
                        font=new Material(source){shader=Shader.Find("Signal/CRTText"),name="Powered CRT font"};
                        font.SetVector("_ScreenY",screenY);font.SetFloat(PowerId,0);
                        fonts.Add(source,font);screenMaterials.Add(font);ownedAssets.Add(font);
                    }
                    label.sharedMaterial=font;
                }
            }
            Radio=gameObject.AddComponent<StationRadioDisplay>();Radio.Initialize(this);
            Signals=gameObject.AddComponent<StationSignalDisplay>();Signals.Initialize(this,director);
            gameObject.AddComponent<StationReception>().Initialize(this,director);
            NightSky=gameObject.AddComponent<StationNightSky>();NightSky.Initialize(this);
            Drawing=gameObject.AddComponent<JournalDrawing>();Drawing.Initialize(this,director);
            foreach(var label in GetComponentsInChildren<TextMesh>(true))
                if(label.name!="Dossier text")LocalizedWorldLabel.Set(label,label.text);
            gameObject.AddComponent<WorldTextDepth>().Initialize(ownedAssets);
            if (app.Stage == AppStage.Loading || app.Stage == AppStage.Splash) SetTitleView();
        }

        public void SetTitleView() { rig.TitleView(); monitorsOn = true; Powered = true; visualStateDirty = true; }
        public void SetArrivalView() { rig.ArrivalView(); monitorsOn = false; Powered = false; powerBlend = 0; visualStateDirty = true; }
        public void SnapToDesk() { CurrentFocus="desk";journalFocused=false;rig.DeskView(true); }
        public void ReturnToDesk() { if (!app.IsOverlayOpen) {journalFocused=false;CurrentFocus="desk";rig.DeskView();app.UI.RefreshSession();} }
        public void Focus(string id) { if (!app.IsOverlayOpen) {journalFocused=id=="journal";CurrentFocus=id;app.Investigation?.NoticeFocus(id);rig.Focus(id);app.UI.RefreshSession();} }
        public void PowerOn() { monitorsOn = true; Powered = true; visualStateDirty = true; app.Sound.PlayPower(); }

        public IEnumerator PlayArrival(float seconds)
        {
            StartCoroutine(DelayedPower(seconds * .35f));
            yield return rig.Arrival(seconds);
        }

        private IEnumerator DelayedPower(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds); PowerOn();
        }

        private void Update()
        {
            if (app == null) return;
            if(app.Stage==AppStage.Intro||app.Stage==AppStage.Room&&app.Investigation?.HasBeresta!=true)Communications.Tick(Time.deltaTime);
            powerBlend = Mathf.MoveTowards(powerBlend, monitorsOn ? 1 : 0, Time.unscaledDeltaTime * 1.2f);
            bool powerChanged = !Mathf.Approximately(previousPowerBlend, powerBlend);
            if (powerChanged || visualStateDirty)
            {
                UpdateVisuals(powerChanged);
                previousPowerBlend = powerBlend;
                visualStateDirty = false;
            }
            Drawing.Tick();
            if (Drawing.OwnsPointer)
            {
                if(hovered!=null){hovered=null;app.UI.SetTooltip(null,null);}return;
            }
            if (!app.UI.AcceptPhysicalInput || app.Stage != AppStage.Room || app.IsOverlayOpen || app.UI.IsAuditOpen || app.UI.InputConsumedThisFrame || Input.GetMouseButton(1) || app.UI.IsPointerOverControl(Input.mousePosition))
            {
                if (hovered != null) { hovered = null; app.UI.SetTooltip(null, null); }
                return;
            }
            StationInteractable target = null;
            if (Physics.Raycast(WorldCamera.ScreenPointToRay(Input.mousePosition), out var hit, 8f, RoomInteractionGeometry.RaycastMask, QueryTriggerInteraction.Ignore)) target = hit.collider.GetComponentInParent<StationInteractable>();
            if (target != hovered)
            {
                hovered = target; app.UI.SetTooltip(target == null ? null : target.displayName, target == null ? null : target.prompt);
            }
            if(target!=null && target.action==RoomAction.TuneFrequency && Mathf.Abs(Input.mouseScrollDelta.y)>.01f){if(Radio.StepFrequency(Input.mouseScrollDelta.y>0?1:-1))app.Sound.PlayClick();}
            if(target!=null&&target.action==RoomAction.CdVolume&&CurrentFocus=="cd-player"&&
                Mathf.Abs(Input.mouseScrollDelta.y)>.01f&&MusicPlayer!=null&&
                MusicPlayer.StepVolume(Input.mouseScrollDelta.y>0?1:-1))
            {
                app.Sound.PlayClick();
                app.UI.SetTooltip(target.displayName,target.prompt);
            }
            if (target != null && Input.GetMouseButtonDown(0)) Activate(target);
        }

        private void UpdateVisuals(bool powerChanged)
        {
            if (powerChanged) foreach (var material in screenMaterials) material.SetFloat(PowerId, powerBlend);
            if (deskLight != null) deskLight.intensity = lampOn ? deskIntensity : 0;
            if (warmBounce != null) warmBounce.intensity = lampOn ? bounceIntensity : 0;
            if (exteriorLight != null) exteriorLight.intensity = exteriorOn ? exteriorIntensity : 0;
            if(lampHaze!=null)lampHaze.enabled=lampOn;
            for(int i=0;i<screenSpill.Length;i++)screenSpill[i].intensity=powerBlend*screenSpillIntensity[i];
            foreach (var label in screenTexts) label.enabled = powerBlend > 0;
            if (lampBulb != null)
            {
                lampProperties.SetColor("_Color", lampOn ? new Color(.95f,.78f,.5f) : new Color(.15f,.14f,.11f));
                lampProperties.SetColor("_EmissionColor", lampOn ? new Color(1.15f,.95f,.6f) : Color.black);
                lampBulb.SetPropertyBlock(lampProperties);
                lampProperties.SetColor("_Color", new Color(.79f,.78f,.69f));
                lampProperties.SetColor("_EmissionColor", lampOn ? new Color(.42f,.27f,.13f) : Color.black);
                if (lampLiner != null) lampLiner.SetPropertyBlock(lampProperties);
            }
            ledProperties.SetColor("_Color", monitorsOn ? new Color(.22f,.8f,.6f) : new Color(.04f,.06f,.05f));
            ledProperties.SetColor("_EmissionColor", monitorsOn ? new Color(.33f,1.2f,.9f) : Color.black);
            foreach (var led in screenLeds) led.SetPropertyBlock(ledProperties);
            if (switches != null) foreach (var item in switches) item.Show(item.action == RoomAction.ToggleLamp ? lampOn : item.action == RoomAction.ToggleMonitors ? monitorsOn : exteriorOn);
        }

        public bool CanInspectCipherNote
        {
            get
            {
                var record=app.Discoveries.FifthRecord;if(record==null||CurrentFocus!=record.drawerFocus)return false;
                foreach(var drawer in GetComponentsInChildren<StationDrawer>())if(drawer.focusId==record.drawerFocus)return drawer.IsOpen;
                return false;
            }
        }

        public void Activate(StationInteractable target)
        {
            if(target==null||app.Stage!=AppStage.Room||app.IsOverlayOpen||app.UI.IsAuditOpen)return;
            if(target.action==RoomAction.OpenCipherNote)
            {
                var drawer=target.GetComponentInParent<StationDrawer>();if(drawer!=null&&drawer.IsOpen){Focus(drawer.focusId);app.OpenCipherNotebook(true);}return;
            }
            if(target.action==RoomAction.ToggleDrawer)
            {
                var drawer=target.GetComponentInParent<StationDrawer>();
                if(drawer!=null&&drawer.Toggle()){app.Sound.PlayClick();Focus(drawer.focusId);}
            }
            else Execute(target.action);
        }

        private void Execute(RoomAction action)
        {
            if(app.Stage!=AppStage.Room)return;
            app.Sound.PlayClick();
            switch (action)
            {
                case RoomAction.FocusChecklist: Focus("checklist"); break;
                case RoomAction.FocusRestrictedFile: Focus("restricted-file"); break;
                case RoomAction.FocusIncidentBoard: Focus("incident-board"); break;
                case RoomAction.FocusMountainSketch: Focus("mountain-sketch"); break;
                case RoomAction.FocusRidgeSketch: Focus("ridge-sketch"); break;
                case RoomAction.FocusAntennaSketch: Focus("antenna-sketch"); break;
                case RoomAction.FocusStationShelves: Focus("station-shelves"); break;
                case RoomAction.FocusChess: Focus("chess"); break;
                case RoomAction.FocusFamilyPhoto: Focus("family-photo"); break;
                case RoomAction.FocusFishingPhoto: Focus("fishing-photo"); break;
                case RoomAction.FocusPartyPhoto: Focus("party-photo"); break;
                case RoomAction.FocusZonePlan: Focus("zone-plan"); break;
                case RoomAction.FocusMap: Focus("map"); break;
                case RoomAction.FocusCamera: Focus("camera"); break;
                case RoomAction.FocusMonitorNote: Focus("monitor-note"); break;
                case RoomAction.FocusCommunications: Focus("communications"); break;
                case RoomAction.OpenAudit: Focus("communications"); app.UI.ToggleAudit(); break;
                case RoomAction.TuneFrequency: Radio.Tune(!Radio.IsEmergency); app.Sound.PlayRetune(); break;
                case RoomAction.FocusRadio: Focus("radio"); break;
                case RoomAction.FocusCdPlayer:
                case RoomAction.CdVolume: Focus("cd-player"); break;
                case RoomAction.ToggleCdMusic:
                case RoomAction.NextCdTrack:
                    if(CurrentFocus!="cd-player"){Focus("cd-player");break;}
                    if(action==RoomAction.ToggleCdMusic)MusicPlayer?.Toggle();else MusicPlayer?.NextTrack();
                    if(hovered!=null)app.UI.SetTooltip(hovered.displayName,hovered.prompt);
                    app.Saves.Save();
                    break;
                case RoomAction.FocusJournal: Focus("journal"); break;
                case RoomAction.PreviousDossier: OpenOrTurnJournal(-1); break;
                case RoomAction.NextDossier: OpenOrTurnJournal(1); break;
                case RoomAction.ToggleLamp: lampOn = !lampOn; visualStateDirty = true; break;
                case RoomAction.ToggleMonitors: monitorsOn = !monitorsOn; visualStateDirty = true; app.Sound.PlayPower(); break;
                case RoomAction.ToggleExterior: exteriorOn = !exteriorOn; visualStateDirty = true; break;
                case RoomAction.ToggleReceiver: SetReceiverPower(!receiverOn); break;
            }
        }

        private void OpenOrTurnJournal(int direction)
        {
            if(journalFocused)Journal.Turn(direction);else Focus("journal");
        }

        public void AttachCheckpoint(Signal.Narrative.MimicInvestigation investigation)
        {var view=GetComponent<CheckpointView>();if(view==null)view=gameObject.AddComponent<CheckpointView>();view.Initialize(this,investigation);}

        public void Capture(ShiftSnapshot save)
        {
            save.focus=CurrentFocus;save.spread=Journal.CurrentPage;save.ink=Drawing.CaptureInk();
            save.lamp=lampOn;save.monitors=monitorsOn;save.exterior=exteriorOn;save.receiver=receiverOn;
            save.emergency=Radio.IsEmergency;save.frequency=Radio.FrequencyMhz;save.manualFrequency=Radio.IsManual;
            foreach(var drawer in GetComponentsInChildren<StationDrawer>())
                if(drawer.focusId=="drawer-left")save.leftDrawer=drawer.IsOpen;else save.rightDrawer=drawer.IsOpen;
            Communications.Capture(save);
            MusicPlayer?.Capture(save);
        }
        public void Restore(ShiftSnapshot save)
        {
            lampOn=save.lamp;monitorsOn=save.monitors;exteriorOn=save.exterior;receiverOn=save.receiver;
            Powered=monitorsOn;powerBlend=monitorsOn?1:0;previousPowerBlend=powerBlend;UpdateVisuals(true);
            Radio.Restore(save.emergency,save.frequency,save.manualFrequency);SetReceiverPower(receiverOn);
            Journal.RestoreSpread(save.spread);Drawing.RestoreInk(save.ink);
            foreach(var drawer in GetComponentsInChildren<StationDrawer>())drawer.Restore(drawer.focusId=="drawer-left"?save.leftDrawer:save.rightDrawer);
            Signals.SnapRestoredState();
            MusicPlayer?.Restore(save);
            CurrentFocus=save.introCompleted?save.focus:"desk";journalFocused=CurrentFocus=="journal";rig.RestoreFocus(CurrentFocus);
        }
        private void DiscoverConsultant(){app.Discoveries.ObserveConsultant();}

        private void OnDestroy()
        {
            if(Journal!=null)Journal.SecretOpened-=DiscoverConsultant;
            foreach (var asset in ownedAssets) if (asset != null) Destroy(asset);
            ownedAssets.Clear();
        }
    }
}
