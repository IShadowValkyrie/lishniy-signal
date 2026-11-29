using System;
using System.Collections.Generic;
using UnityEngine;
using Signal.Core;

namespace Signal.Room
{
    /// <summary>One physical spread per dossier. Content is independent of future identity simulation.</summary>
    public sealed class ExpeditionJournal : MonoBehaviour
    {
        [Serializable] private sealed class Dossier { public string name="",role="",id="",bio="",marks="",facts=""; }
        [Serializable] private sealed class Catalogue { public Dossier[] people=new Dossier[0]; }
        public Transform leftPage,rightPage;
        public int CurrentPage { get; private set; }
        public const int FirstSpread=-12,LastSpread=11;
        public int PageCount => LastSpread-FirstSpread+1;
        public event Action SecretOpened;
        public event Action SpreadChanged;
        private Dossier[] entries;
        private Transform leftContent,rightContent;
        private Material portraitMaterial;
        private Mesh portraitMesh;
        private Texture2D personnelPortraits, secretPortrait;
        private readonly List<TextMesh> labels=new List<TextMesh>();
        private Font font;
        private TextMesh marksHeading,factsHeading,caseNumber,archiveStamp;
        private Material ruleMaterial;
        private Material pageMaterial;
        private readonly List<Mesh> rules=new List<Mesh>();

        public void Initialize()
        {
            if(entries!=null)return;
            var source=Resources.Load<TextAsset>("Settings/ExpeditionDossiers");
            entries=JsonUtility.FromJson<Catalogue>(source.text).people;
            font=Resources.Load<Font>("Fonts/DejaVuSansMono");
            pageMaterial=new Material(leftPage.GetComponent<Renderer>().sharedMaterial){name="Dossier ivory stock",color=new Color(.90f,.87f,.77f)};
            leftPage.GetComponent<Renderer>().sharedMaterial=pageMaterial;rightPage.GetComponent<Renderer>().sharedMaterial=pageMaterial;
            leftPage.localRotation=Quaternion.Euler(0,0,.7f);rightPage.localRotation=Quaternion.Euler(0,0,-.7f);
            leftContent=Content(leftPage,"Dossier left content");rightContent=Content(rightPage,"Dossier right content");
            personnelPortraits=Resources.Load<Texture2D>("Art/ExpeditionPortraitsCutout");
            secretPortrait=Resources.Load<Texture2D>("Art/SecretPortraitCutout");
            portraitMaterial=new Material(Shader.Find("Signal/DossierPortrait")){name="Expedition dossier portrait",mainTexture=personnelPortraits};
            portraitMaterial.mainTextureScale=new Vector2(1f/3f,1);
            var photo=new GameObject("Personnel photograph");photo.transform.SetParent(leftContent,false);
            photo.transform.localPosition=new Vector3(0,.0003f,.007f);
            portraitMesh=new Mesh{name="Dossier photograph plane"};
            portraitMesh.vertices=new[]{new Vector3(-.092f,0,-.092f),new Vector3(.092f,0,-.092f),new Vector3(.092f,0,.092f),new Vector3(-.092f,0,.092f)};
            portraitMesh.uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)};portraitMesh.triangles=new[]{0,2,1,0,3,2};portraitMesh.RecalculateNormals();
            photo.AddComponent<MeshFilter>().sharedMesh=portraitMesh;photo.AddComponent<MeshRenderer>().sharedMaterial=portraitMaterial;
            Add(leftContent,.187f,.010f);Add(leftContent,.153f,.021f);Add(leftContent,.122f,.0105f);
            Add(leftContent,-.109f,.012f);Add(leftContent,-.185f,.010f);
            Add(rightContent,.114f,.013f);Add(rightContent,-.054f,.013f);Add(rightContent,-.185f,.010f);
            var ink=new Color(.009f,.012f,.010f);var red=new Color(.12f,.020f,.012f);
            labels[0].color=red;
            labels[1].font=Resources.Load<Font>("Fonts/DejaVuSans");labels[1].GetComponent<Renderer>().sharedMaterial=labels[1].font.material;labels[1].fontStyle=FontStyle.Bold;
            labels[1].color=ink;labels[2].color=ink;
            labels[4].color=labels[7].color=ink;
            marksHeading=Add(rightContent,.151f,.0105f,false);factsHeading=Add(rightContent,-.016f,.0105f,false);
            marksHeading.fontStyle=factsHeading.fontStyle=FontStyle.Bold;marksHeading.color=factsHeading.color=ink;
            foreach(var heading in new[]{marksHeading,factsHeading})
            {
                heading.font=labels[1].font;heading.GetComponent<Renderer>().sharedMaterial=heading.font.material;
                heading.characterSize=.0125f*.17f;
            }
            caseNumber=Add(leftContent,.187f,.0085f,false);caseNumber.transform.localPosition=new Vector3(.102f,.001f,.187f);caseNumber.color=red;
            archiveStamp=Add(rightContent,.187f,.010f,false);archiveStamp.color=red;
            ruleMaterial=new Material(Shader.Find("Unlit/Color")){name="Dossier printed ink",color=new Color(.020f,.034f,.027f)};
            Rule(leftContent,.169f,.0015f);Rule(leftContent,-.093f,.0005f);
            Rule(leftContent,-.173f,.0006f);Rule(rightContent,-.173f,.0006f);
            Localization.Changed+=Show;Show();
        }
        private Transform Content(Transform page,string title)
        {
            var go=new GameObject(title);go.transform.SetParent(page,false);go.transform.localPosition=new Vector3(0,.0065f,0);return go.transform;
        }
        private TextMesh Add(Transform parent,float z,float size,bool track=true)
        {
            var go=new GameObject("Dossier text");go.transform.SetParent(parent,false);go.transform.localPosition=new Vector3(-.145f,.001f,z);go.transform.localRotation=Quaternion.Euler(90,0,0);
            var label=go.AddComponent<TextMesh>();label.font=font;label.fontSize=64;label.characterSize=size*.17f;label.anchor=TextAnchor.UpperLeft;label.alignment=TextAlignment.Left;label.lineSpacing=1.05f;label.color=new Color(.009f,.012f,.010f);
            go.GetComponent<MeshRenderer>().sharedMaterial=font.material;if(track)labels.Add(label);return label;
        }
        public void RestoreSpread(int spread)
        {
            CurrentPage=Mathf.Clamp(spread,FirstSpread,LastSpread);Show();SpreadChanged?.Invoke();
        }
        public void Turn(int direction)
        {
            int next=Mathf.Clamp(CurrentPage+direction,FirstSpread,LastSpread);
            if(next==CurrentPage)return;
            CurrentPage=next;Show();SpreadChanged?.Invoke();
            if(CurrentPage==LastSpread)SecretOpened?.Invoke();
        }
        private void Show()
        {
            bool filled=(CurrentPage>=0&&CurrentPage<entries.Length)||CurrentPage==LastSpread;
            foreach(Transform child in leftContent)child.gameObject.SetActive(filled||child==labels[4].transform);
            foreach(Transform child in rightContent)child.gameObject.SetActive(filled||child==labels[7].transform);
            string previous=CurrentPage==FirstSpread?Localization.Text("НАЧАЛО БЛОКНОТА"):Localization.Text("← ПРЕДЫДУЩИЙ РАЗВОРОТ");
            string next=CurrentPage==LastSpread?Localization.Text("КОНЕЦ БЛОКНОТА"):Localization.Text("ДАЛЕЕ →");
            string folio=(CurrentPage-FirstSpread+1)+" / "+PageCount+"          "+next;
            if(!filled){labels[4].text=previous;labels[7].text=folio;return;}
            if(CurrentPage==LastSpread)
            {
                portraitMaterial.mainTexture=secretPortrait;portraitMaterial.mainTextureScale=Vector2.one;portraitMaterial.mainTextureOffset=Vector2.zero;
                string[] secret={Localization.Text("ВКЛЕЙКА / БЕЗ НОМЕРА"),Localization.Text("Особый консультант"),Localization.Text("В списке экспедиции не значится."),Localization.Text("Совпадение? Вряд ли."),Localization.Text("← НАЗАД К ДОСЬЕ"),Localization.Text("СОВЕРШЕННО НЕСЕКРЕТНО\n\nЭтот человек знает,\nпочему здесь четыре сигнала.\n\nНо пока ничего не объясняет."),Localization.Text("ПРИМЕЧАНИЕ ДЕЖУРНОГО\n\nФотографию не выбрасывать.\n\nНа всякий случай."),Localization.Text("КОНЕЦ БЛОКНОТА")};
                for(int i=0;i<labels.Count;i++)labels[i].text=secret[i];labels[4].text=previous;labels[7].text=folio;FormatSections(true);return;
            }
            portraitMaterial.mainTexture=personnelPortraits;portraitMaterial.mainTextureScale=new Vector2(1f/3f,1);
            var person=entries[CurrentPage];
            string[] text={Localization.Text(person.id),Localization.Text(person.name),Localization.Text(person.role),Localization.Text(person.bio),Localization.Text("← ПРЕДЫДУЩЕЕ ДОСЬЕ"),Localization.Text(person.marks),Localization.Text(person.facts),(CurrentPage+1)+" / "+entries.Length+Localization.Text("                 ДАЛЕЕ →")};
            for(int i=0;i<labels.Count;i++)labels[i].text=text[i];
            labels[4].text=previous;labels[7].text=folio;

            // Anna's cutout extends 17 pixels into the third atlas cell.
            // Leave a small transparent margin before Viktor's portrait.
            const float viktorLeftInset=24f/2172f;
            float portraitInset=CurrentPage==2?viktorLeftInset:0f;
            portraitMaterial.mainTextureScale=new Vector2(1f/3f-portraitInset,1);
            portraitMaterial.mainTextureOffset=new Vector2(CurrentPage/3f+portraitInset,0);
            FormatSections(false);
        }
        private void FormatSections(bool secret)
        {
            TextMesh[] heads={marksHeading,factsHeading};
            for(int i=0;i<2;i++)
            {
                string value=labels[5+i].text;int split=value.IndexOf('\n');
                heads[i].text="0"+(i+1)+" / "+(split<0?value:value.Substring(0,split));
                labels[5+i].text=split<0?"":value.Substring(split).TrimStart('\n');
            }
            caseNumber.text=secret?Localization.Text("Б/Н"):"№ "+(CurrentPage+1).ToString("00");
            archiveStamp.text=secret?Localization.Text("ВЛОЖЕНИЕ / БЕЗ РЕГИСТРАЦИИ"):Localization.Text("СЕВЕР-7 / ПРОВЕРКА ЛИЧНОСТИ");
        }
        private void Rule(Transform parent,float z,float thickness)
        {
            var go=new GameObject("Printed dossier divider");go.transform.SetParent(parent,false);go.transform.localPosition=new Vector3(0,.0001f,z);
            var mesh=new Mesh{name="Printed rule"};mesh.vertices=new[]{new Vector3(-.145f,0,-thickness/2),new Vector3(.139f,0,-thickness/2),new Vector3(.139f,0,thickness/2),new Vector3(-.145f,0,thickness/2)};
            mesh.triangles=new[]{0,2,1,0,3,2};mesh.RecalculateNormals();rules.Add(mesh);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=ruleMaterial;
        }
        private void OnDestroy()
        {
            Localization.Changed-=Show;
            if(portraitMaterial!=null)Destroy(portraitMaterial);if(portraitMesh!=null)Destroy(portraitMesh);
            if(pageMaterial!=null)Destroy(pageMaterial);if(ruleMaterial!=null)Destroy(ruleMaterial);foreach(var mesh in rules)if(mesh!=null)Destroy(mesh);
        }
    }
}
