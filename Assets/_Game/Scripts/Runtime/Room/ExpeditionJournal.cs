using System;
using System.Collections.Generic;
using UnityEngine;

namespace Signal.Room
{
    /// <summary>One physical spread per dossier. Content is independent of future identity simulation.</summary>
    public sealed class ExpeditionJournal : MonoBehaviour
    {
        [Serializable] private sealed class Dossier { public string name="",role="",id="",bio="",marks="",facts=""; }
        [Serializable] private sealed class Catalogue { public Dossier[] people=new Dossier[0]; }
        public Transform leftPage,rightPage;
        public int CurrentPage { get; private set; }
        public int PageCount => entries == null ? 0 : entries.Length+1;
        private Dossier[] entries;
        private Transform leftContent,rightContent;
        private Material portraitMaterial;
        private Mesh portraitMesh;
        private readonly List<TextMesh> labels=new List<TextMesh>();
        private Font font;

        public void Initialize()
        {
            if(entries!=null)return;
            var source=Resources.Load<TextAsset>("Settings/ExpeditionDossiers");
            entries=JsonUtility.FromJson<Catalogue>(source.text).people;
            font=Resources.Load<Font>("Fonts/DejaVuSans");
            leftContent=Content(leftPage,"Dossier left content");rightContent=Content(rightPage,"Dossier right content");
            portraitMaterial=new Material(Shader.Find("Unlit/Texture")){name="Expedition dossier portrait",mainTexture=Resources.Load<Texture2D>("Art/ExpeditionPortraits")};
            portraitMaterial.mainTextureScale=new Vector2(1f/3f,1);
            var photo=new GameObject("Personnel photograph");photo.transform.SetParent(leftContent,false);
            photo.transform.localPosition=new Vector3(-.025f,.0003f,.020f);
            portraitMesh=new Mesh{name="Dossier photograph plane"};
            portraitMesh.vertices=new[]{new Vector3(-.078f,0,-.078f),new Vector3(.078f,0,-.078f),new Vector3(.078f,0,.078f),new Vector3(-.078f,0,.078f)};
            portraitMesh.uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)};portraitMesh.triangles=new[]{0,2,1,0,3,2};portraitMesh.RecalculateNormals();
            photo.AddComponent<MeshFilter>().sharedMesh=portraitMesh;photo.AddComponent<MeshRenderer>().sharedMaterial=portraitMaterial;
            Add(leftContent,.17f,.011f);Add(leftContent,.145f,.017f);Add(leftContent,.119f,.011f);
            Add(leftContent,-.075f,.0125f);Add(leftContent,-.185f,.010f);
            Add(rightContent,.17f,.0125f);Add(rightContent,-.022f,.0125f);Add(rightContent,-.185f,.010f);
            Show();
        }
        private Transform Content(Transform page,string title)
        {
            var go=new GameObject(title);go.transform.SetParent(page,false);go.transform.localPosition=new Vector3(0,.0065f,0);return go.transform;
        }
        private void Add(Transform parent,float z,float size)
        {
            var go=new GameObject("Dossier text");go.transform.SetParent(parent,false);go.transform.localPosition=new Vector3(-.145f,.001f,z);go.transform.localRotation=Quaternion.Euler(90,0,0);
            var label=go.AddComponent<TextMesh>();label.font=font;label.fontSize=64;label.characterSize=size*.17f;label.anchor=TextAnchor.UpperLeft;label.alignment=TextAlignment.Left;label.lineSpacing=1.15f;label.color=new Color(.055f,.06f,.05f);
            go.GetComponent<MeshRenderer>().sharedMaterial=font.material;labels.Add(label);
        }
        public void Turn(int direction)
        {
            CurrentPage=Mathf.Clamp(CurrentPage+direction,0,entries.Length);Show();
        }
        private void Show()
        {
            if(CurrentPage==entries.Length)
            {
                portraitMaterial.mainTexture=Resources.Load<Texture2D>("Art/SecretPortrait");portraitMaterial.mainTextureScale=Vector2.one;portraitMaterial.mainTextureOffset=Vector2.zero;
                string[] secret={"ВКЛЕЙКА / БЕЗ НОМЕРА","Особый консультант","В списке экспедиции не значится.","Запись на обороте:\n«Совпадение? Вряд ли». ","← НАЗАД К ДОСЬЕ","СОВЕРШЕННО НЕСЕКРЕТНО\n\nЭтот человек знает,\nпочему здесь четыре сигнала.\n\nНо пока ничего не объясняет.","ПРИМЕЧАНИЕ ДЕЖУРНОГО\n\nФотографию не выбрасывать.\n\nНа всякий случай.","КОНЕЦ БЛОКНОТА"};
                for(int i=0;i<labels.Count;i++)labels[i].text=secret[i];return;
            }
            portraitMaterial.mainTexture=Resources.Load<Texture2D>("Art/ExpeditionPortraits");portraitMaterial.mainTextureScale=new Vector2(1f/3f,1);
            var person=entries[CurrentPage];
            string[] text={person.id,person.name,person.role,person.bio,"← ПРЕДЫДУЩЕЕ ДОСЬЕ",person.marks,person.facts,(CurrentPage+1)+" / "+entries.Length+"                 ДАЛЕЕ →"};
            for(int i=0;i<labels.Count;i++)labels[i].text=text[i];
            labels[4].text=CurrentPage==0?"НАЧАЛО КАРТОТЕКИ":"← ПРЕДЫДУЩЕЕ ДОСЬЕ";

            portraitMaterial.mainTextureOffset=new Vector2(CurrentPage/3f,0);
        }
        private void OnDestroy(){if(portraitMaterial!=null)Destroy(portraitMaterial);if(portraitMesh!=null)Destroy(portraitMesh);}
    }
}
