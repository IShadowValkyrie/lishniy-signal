using System.Collections;
using Signal.Core;
using UnityEngine;

namespace Signal.Room
{
    public sealed class StationCameraRig : MonoBehaviour
    {
        private StationDirector app;
        private Vector3 targetPosition, targetLook;
        private float blend = 5;
        private bool titleView, controlled;
        private float yaw, pitch;
        private Vector3 previousMouse;
        private Vector3 deskPosition = new Vector3(0, 1.63f, -.83f);
        private Vector3 deskLook = new Vector3(0, 1.53f, 1.55f);

        public bool IsSettled => Vector3.SqrMagnitude(transform.position-targetPosition)<.0001f
            && Quaternion.Angle(transform.rotation,Quaternion.LookRotation(targetLook-targetPosition)*Quaternion.Euler(pitch,yaw,0))<1f;

        public void Initialize(StationDirector director) { app = director; }
        public void TitleView()
        {
            titleView = true; controlled = false;
            Snap(new Vector3(-2.6f, 1.95f, -2.55f), new Vector3(-.8f, 1.57f, 1.5f));
        }
        public void ArrivalView()
        {
            titleView = false; controlled = true;
            Snap(new Vector3(-2.15f, 1.78f, -2.5f), new Vector3(.1f, 1.5f, 1.4f));
        }
        public void DeskView(bool immediate = false)
        {
            titleView = false; controlled = false; yaw = pitch = 0;
            targetPosition = deskPosition; targetLook = deskLook; blend = 4;
            if (immediate) Snap(targetPosition, targetLook);
        }
        public void Focus(string id)
        {
            titleView = false; controlled = false; yaw = pitch = 0; blend = 3;
            switch (id)
            {
                case "monitor-note":
                    var note=app.CurrentRoom.transform.Find("Instruments/Security terminal/Useful monitor note");
                    if(note==null){DeskView();break;}
                    targetLook=note.position;
                    targetPosition=note.position-note.forward*.34f;
                    break;
                case "map": targetPosition = new Vector3(-.65f, 1.68f, .48f); targetLook = new Vector3(-1, 1.53f, 1.5f); break;
                case "camera": targetPosition = new Vector3(0, 1.64f, .45f); targetLook = new Vector3(0, 1.6f, 1.4f); break;
                case "communications": targetPosition=new Vector3(.79f,1.68f,.5f); targetLook=new Vector3(.91f,1.66f,1.4f); break;
                case "radio": targetPosition = new Vector3(-.95f, 1.4f, .46f); targetLook = new Vector3(-.95f, 1.23f, .95f); break;
                case "cd-player":
                    var device=app.CurrentRoom.transform.Find("Instruments/Desk CD player");
                    if(device==null){DeskView();break;}
                    targetPosition=device.TransformPoint(new Vector3(.04f,.25f,-.51f));
                    targetLook=device.TransformPoint(new Vector3(.025f,.048f,-.105f));
                    break;
                case "restricted-file": targetPosition=new Vector3(1.65f,1.83f,.35f); targetLook=new Vector3(1.65f,1.13f,.66f); break;
                case "mountain-sketch": ShelfSketch("Pinned mountain survey",.56f); break;
                case "ridge-sketch": ShelfSketch("Pinned ridge study",.43f); break;
                case "antenna-sketch": ShelfSketch("Pinned antenna study",.43f); break;
                case "station-shelves": targetPosition=new Vector3(-1.25f,2.20f,2.0f); targetLook=new Vector3(-3.30f,2.10f,2.0f); break;
                case "chess": targetPosition=new Vector3(-3.20f,1.48f,-1.48f); targetLook=new Vector3(-2.85f,.84f,-.82f); break;
                case "family-photo": targetPosition=new Vector3(1.88f,1.48f,.51f); targetLook=new Vector3(1.88f,1.24f,1.12f); break;
                case "fishing-photo": targetPosition=new Vector3(-2.77f,2.28f,.43f); targetLook=new Vector3(-2.77f,2.20f,1.27f); break;
                case "party-photo": targetPosition=new Vector3(-2.40f,2.18f,-1.85f); targetLook=new Vector3(-3.37f,2.18f,-1.85f); break;
                case "zone-plan": targetPosition=new Vector3(-2.03f,2.13f,-.32f); targetLook=new Vector3(-3.39f,2.13f,-.32f); break;
                case "incident-board": targetPosition=new Vector3(1.90f,2.15f,-.3f); targetLook=new Vector3(3.39f,2.15f,-.3f); break;
                case "checklist": targetPosition=new Vector3(2.69f,1.58f,1.66f); targetLook=new Vector3(2.69f,1.58f,2.215f); break;
                case "drawer-left": targetPosition=new Vector3(-1.8f,1.30f,-.08f);targetLook=new Vector3(-1.8f,.68f,.10f);break;
                case "drawer-right": targetPosition=new Vector3(1.8f,1.30f,-.08f);targetLook=new Vector3(1.8f,.68f,.10f);break;
                case "journal": targetPosition = new Vector3(.34f, 1.70f, .49f); targetLook = new Vector3(.34f, 1.12f, .57f); break;
                default: DeskView(); break;
            }
        }

        private void ShelfSketch(string name,float distance)
        {
            var shelves=app.CurrentRoom.transform.Find("Station wall shelves");
            var sheet=shelves!=null?shelves.Find(name):null;
            if(sheet==null){DeskView();return;}
            targetLook=sheet.position;
            targetPosition=sheet.position-shelves.forward*distance;
        }

        public void RestoreFocus(string id){Focus(id);Snap(targetPosition,targetLook);}
        public IEnumerator Arrival(float seconds)
        {
            controlled = true;
            Vector3 start = transform.position;
            Vector3 middle = new Vector3(-.7f, 1.93f, -1.35f);
            Vector3 initialLook = new Vector3(.1f, 1.5f, 1.4f);
            float elapsed = 0;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / seconds));
                var a = Vector3.Lerp(start, middle, t); var b = Vector3.Lerp(middle, deskPosition, t);
                transform.position = Vector3.Lerp(a, b, t);
                transform.rotation = Quaternion.LookRotation(Vector3.Lerp(initialLook, deskLook, t) - transform.position);
                yield return null;
            }
            DeskView(true); controlled = false;
        }

        private void Snap(Vector3 position, Vector3 look)
        {
            transform.position = position; transform.rotation = Quaternion.LookRotation(look - position);
            targetPosition = position; targetLook = look;
        }

        private void LateUpdate()
        {
            if (app == null || controlled) return;
            if (titleView)
            {
                float motion = app.Preferences.ReducedMotion ? 0 : 1;
                float time = Time.unscaledTime;
                transform.position = targetPosition + new Vector3(Mathf.Sin(time * .11f) * .055f, Mathf.Sin(time * .17f) * .025f, 0) * motion;
                transform.rotation = Quaternion.LookRotation(targetLook - transform.position);
                return;
            }
            if ((app.Stage != AppStage.Room && app.Stage != AppStage.Intro) || app.IsOverlayOpen || app.UI.IsAuditOpen) { previousMouse = Input.mousePosition; return; }
            if (app.Stage==AppStage.Intro) { yaw=pitch=0; }
            if (app.UI.AcceptPhysicalInput && app.Stage==AppStage.Room && Input.GetMouseButtonDown(1)) previousMouse = Input.mousePosition;
            if (app.UI.AcceptPhysicalInput && app.Stage==AppStage.Room && Input.GetMouseButton(1)
                && (app.CurrentRoom.Drawing==null||!app.CurrentRoom.Drawing.BlocksLook))
            {
                Vector3 delta = Input.mousePosition - previousMouse;
                yaw = Mathf.Clamp(yaw + delta.x * .065f * app.Preferences.Sensitivity, -70, 70);
                pitch = Mathf.Clamp(pitch - delta.y * .065f * app.Preferences.Sensitivity, -27, 28);
            }
            previousMouse = Input.mousePosition;
            var targetRotation = Quaternion.LookRotation(targetLook - targetPosition) * Quaternion.Euler(pitch, yaw, 0);
            float t = app.Preferences.ReducedMotion ? 1 : 1 - Mathf.Exp(-blend * Time.unscaledDeltaTime);
            transform.position = Vector3.Lerp(transform.position, targetPosition, t);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, t);
        }
    }
}
