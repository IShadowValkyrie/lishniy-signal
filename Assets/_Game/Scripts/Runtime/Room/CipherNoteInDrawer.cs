using System.Collections.Generic;
using Signal.Core;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Signal.Room
{
    /// <summary>The decoded fourth-page permit reveals a compartment, not the fifth-page solution.</summary>
    public sealed class CipherNoteInDrawer : MonoBehaviour
    {
        private StationDirector app;
        private List<Object> owned;
        private bool built;
        private GameObject physicalNote;
        public void Initialize(StationDirector director,List<Object> assets)
        {
            app=director;owned=assets;app.Discoveries.FifthNoteRevealed+=BuildNote;Localization.Changed+=RefreshLocale;
            if(app.Discoveries.FifthNoteFound)BuildNote();
        }
        private void RefreshLocale()
        {
            if(physicalNote!=null)physicalNote.SetActive(app.Discoveries.FifthNoteFound);
            if(app.Discoveries.FifthNoteFound)BuildNote();
        }
        private void BuildNote()
        {
            if(built){if(physicalNote!=null)physicalNote.SetActive(app.Discoveries.FifthNoteFound);return;}
            if(app.Discoveries.FifthRecord==null)return;
            StationDrawer target=null;foreach(var drawer in GetComponentsInChildren<StationDrawer>())if(drawer.focusId==app.Discoveries.FifthRecord.drawerFocus)target=drawer;
            if(target==null)return;built=true;
            var note=new GameObject("Folded fifth cipher note");physicalNote=note;note.transform.SetParent(target.ContentsRoot!=null?target.ContentsRoot:target.transform,false);note.transform.localPosition=new Vector3(.11f,-.078f,.052f);
            var material=new Material(Shader.Find("Standard")){name="Fifth cipher note aged paper",color=new Color(.76f,.73f,.58f)};material.SetFloat("_Glossiness",.08f);owned.Add(material);
            var paper=GameObject.CreatePrimitive(PrimitiveType.Cube);paper.name="Folded cipher slip";paper.transform.SetParent(note.transform,false);paper.transform.localScale=new Vector3(.12f,.002f,.055f);paper.GetComponent<Renderer>().sharedMaterial=material;Object.Destroy(paper.GetComponent<Collider>());
            var caption=new GameObject("Fifth record stamp");caption.transform.SetParent(note.transform,false);caption.transform.localPosition=new Vector3(0,.0012f,0);caption.transform.localRotation=Quaternion.Euler(90,0,0);
            var text=caption.AddComponent<TextMesh>();text.text="K5";text.font=Resources.Load<Font>("Fonts/DejaVuSansMono");text.fontSize=64;text.characterSize=.005f;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.color=new Color(.12f,.06f,.04f);caption.GetComponent<Renderer>().sharedMaterial=text.font.material;
            LocalizedWorldLabel.Fit(text,new Vector2(.07f,.03f));note.AddComponent<WorldTextDepth>().Initialize(owned);
            var hit=note.AddComponent<BoxCollider>();hit.size=new Vector3(.125f,.012f,.058f);
            var interaction=note.AddComponent<StationInteractable>();interaction.action=RoomAction.OpenCipherNote;interaction.displayName="Сложенная записка / K5";interaction.prompt="Нажмите, чтобы прочитать";
        }
        private void OnDestroy(){Localization.Changed-=RefreshLocale;if(app!=null&&app.Discoveries!=null)app.Discoveries.FifthNoteRevealed-=BuildNote;}
    }
}
