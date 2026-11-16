using Signal.Core;
using UnityEngine;

namespace Signal.Room
{
    /// <summary>One reversible inspection animation; dormant when stationary.</summary>
    [DisallowMultipleComponent]
    public sealed class StationDrawer : MonoBehaviour
    {
        public string focusId;
        public Vector3 closedPosition;
        public float travel=.70f;
        public Transform intermediateRunners;
        public bool IsOpen { get; private set; }
        public bool IsMoving => enabled;
        public Transform ContentsRoot { get; private set; }
        private StationDirector app;
        private StationInteractable interaction;
        private float progress,velocity;

        public void Initialize(StationDirector director)
        {
            app=director;interaction=GetComponent<StationInteractable>();
            ContentsRoot=transform.Find("Working supplies");if(ContentsRoot==null)ContentsRoot=transform.Find("Station service materials");
            IsOpen=false;progress=velocity=0;transform.localPosition=closedPosition;enabled=false;
            UpdateRunners();RefreshPrompt();UpdateContentsVisibility();
        }
        public void Restore(bool open)
        {
            IsOpen=open;progress=open?1:0;velocity=0;enabled=false;
            transform.localPosition=closedPosition+Vector3.back*(travel*progress);UpdateRunners();RefreshPrompt();UpdateContentsVisibility();Physics.SyncTransforms();
        }
        public bool Toggle()
        {
            if(app==null||app.Stage!=AppStage.Room||app.IsOverlayOpen||app.UI.IsAuditOpen)return false;
            IsOpen=!IsOpen;enabled=true;RefreshPrompt();UpdateContentsVisibility();return true;
        }
        private void UpdateContentsVisibility()
        {
            if(ContentsRoot==null)return;
            bool visible=IsOpen||progress>0;
            if(ContentsRoot.gameObject.activeSelf!=visible)ContentsRoot.gameObject.SetActive(visible);
        }
        private void UpdateRunners()
        {
            if(intermediateRunners!=null)intermediateRunners.localPosition=closedPosition+Vector3.back*(travel*progress*.5f);
        }
        private void RefreshPrompt(){if(interaction!=null)interaction.prompt=IsOpen?"Нажмите, чтобы задвинуть ящик":"Нажмите, чтобы открыть и осмотреть";}
        private void Update()
        {
            if(app==null||app.Stage!=AppStage.Room||app.IsOverlayOpen)return;
            float target=IsOpen?1:0;
            progress=Mathf.Clamp01(Mathf.SmoothDamp(progress,target,ref velocity,.12f,Mathf.Infinity,Time.unscaledDeltaTime));
            if(Mathf.Abs(progress-target)<.0008f&&Mathf.Abs(velocity)<.01f){progress=target;velocity=0;enabled=false;}
            transform.localPosition=closedPosition+Vector3.back*(travel*progress);
            UpdateRunners();
            UpdateContentsVisibility();
            // Quiet pause has no physics steps, but the moving drawer must remain clickable.
            Physics.SyncTransforms();
        }
    }
}
