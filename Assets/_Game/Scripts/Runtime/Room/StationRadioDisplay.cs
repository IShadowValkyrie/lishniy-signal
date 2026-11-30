using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Signal.Room
{
    public sealed class StationRadioDisplay : MonoBehaviour
    {
        public event System.Action Changed;
        public bool OnGroupFrequency => IsEmergency && Mathf.Abs(FrequencyMhz-156.8f)<.012f;
        public const string WorkingFrequency = "164.250 MHz", EmergencyFrequency = "156.800 MHz";
        public float FrequencyMhz { get; private set; } = 164.25f;
        public string Frequency => FrequencyMhz.ToString("0.000",CultureInfo.InvariantCulture)+" MHz";
        public bool IsManual { get; private set; }
        public bool IsEmergency { get; private set; }
        private Transform needle, tuningKnob, powerKnob, volumeFace, volumeMark;
        private Quaternion powerKnobRest, volumeFaceRest, volumeMarkRest;
        private Vector3 volumeMarkOffset;
        private float receiverPower, receiverTarget;
        private float tuningPosition, tuningTarget;
        private Material tuningMarkMaterial;
        private readonly TextMesh[] divisions = new TextMesh[5];
        public void Initialize(StationRoom room)
        {
            foreach (var item in room.GetComponentsInChildren<Transform>()) if (item.name == "Tuning needle") needle = item;
            if(needle!=null)
            {
                var scale=needle.parent.Find("Analogue tuning scale");
                if(scale!=null)for(int i=0;i<5;i++)divisions[i]=scale.Find("Dial label "+i)?.GetComponent<TextMesh>();
            }
            if(needle!=null)CreateTuningControl(needle.parent);
            powerKnob=room.transform.Find("Instruments/Radio receiver/Power and volume");
            if(powerKnob==null)
            {
                foreach(var item in room.GetComponentsInChildren<Transform>())
                    if(item.name=="Power and volume"){powerKnob=item;break;}
            }
            if(powerKnob!=null)
            {
                powerKnobRest=powerKnob.localRotation;
                volumeFace=powerKnob.parent.Find("Volume dial face");
                volumeMark=powerKnob.parent.Find("Volume dial mark");
                if(volumeFace!=null)volumeFaceRest=volumeFace.localRotation;
                if(volumeMark!=null)
                {
                    volumeMarkOffset=volumeMark.localPosition-powerKnob.localPosition;
                    volumeMarkRest=volumeMark.localRotation;
                }
            }
            receiverPower=receiverTarget=room.ReceiverOn?1:0;
            Tune(false);
            tuningPosition=tuningTarget;
            ApplyTuningPose();
        }
        public void SetReceiverPower(bool on)
        {
            receiverTarget=on?1:0;
        }
        private void Update()
        {
            receiverPower=Mathf.MoveTowards(receiverPower,receiverTarget,Time.unscaledDeltaTime*5f);
            if(powerKnob!=null)
            {
                float angle=Mathf.Lerp(-42,0,receiverPower);
                var turn=Quaternion.AngleAxis(angle,powerKnobRest*Vector3.up);
                powerKnob.localRotation=turn*powerKnobRest;
                if(volumeFace!=null)volumeFace.localRotation=turn*volumeFaceRest;
                if(volumeMark!=null)
                {
                    volumeMark.localPosition=powerKnob.localPosition+turn*volumeMarkOffset;
                    volumeMark.localRotation=turn*volumeMarkRest;
                }
            }
            if(tuningPosition!=tuningTarget)
            {
                tuningPosition=Mathf.MoveTowards(tuningPosition,tuningTarget,Time.unscaledDeltaTime*1.6f);
                ApplyTuningPose();
            }
        }
        public void Tune(bool emergency)
        {
            IsEmergency=emergency;IsManual=false;FrequencyMhz=emergency?156.8f:164.25f;
            for(int i=0;i<divisions.Length;i++)if(divisions[i]!=null)divisions[i].text=((emergency?152:162)+i*2).ToString();
            UpdateTuningPose();Changed?.Invoke();
        }
        public void Restore(bool emergency,float frequency,bool manual)
        {
            Tune(emergency);FrequencyMhz=frequency;IsManual=manual;UpdateTuningPose();Changed?.Invoke();
        }
        public bool StepFrequency(int direction)
        {
            float minimum=IsEmergency?151:161;
            float next=Mathf.Clamp(FrequencyMhz+Mathf.Sign(direction)*.025f,minimum,minimum+10);
            if(Mathf.Approximately(next,FrequencyMhz))return false;
            FrequencyMhz=next;IsManual=true;UpdateTuningPose();Changed?.Invoke();return true;
        }
        private void UpdateTuningPose()
        {
            tuningTarget=Mathf.Clamp01((FrequencyMhz-(IsEmergency?151:161))/10);
        }
        private void ApplyTuningPose()
        {
            if(needle!=null)
            {
                var position=needle.localPosition;
                position.x=Mathf.Lerp(-.145f,.143f,tuningPosition);
                needle.localPosition=position;
            }
            if(tuningKnob!=null)tuningKnob.localRotation=Quaternion.Euler(0,0,-270*tuningPosition);
        }
        private void CreateTuningControl(Transform receiver)
        {
            tuningKnob=receiver.Find("Frequency tuning knob");
            if(tuningKnob!=null)return;
            var volume=receiver.Find("Power and volume");
            Material black=volume.GetComponent<Renderer>().sharedMaterial;
            Material metal=receiver.Find("Receiver body").GetComponent<Renderer>().sharedMaterial;
            var root=new GameObject("Frequency tuning knob");root.transform.SetParent(receiver,false);
            root.transform.localPosition=new Vector3(.25f,.075f,-.218f);tuningKnob=root.transform;
            root.layer=volume.gameObject.layer;
            var collider=root.AddComponent<BoxCollider>();collider.size=new Vector3(.09f,.09f,.05f);
            var control=root.AddComponent<StationInteractable>();control.action=RoomAction.TuneFrequency;
            control.displayName="Настройка частоты";control.prompt="Колесо — частота · ЛКМ — переключить диапазон";
            Cylinder("Tuning knob shaft",root.transform,new Vector3(0,0,.012f),new Vector3(.059f,.014f,.059f),black);
            Cylinder("Tuning knob rim",root.transform,new Vector3(0,0,.002f),new Vector3(.079f,.006f,.079f),metal);
            Cylinder("Tuning knob grip",root.transform,new Vector3(0,0,-.007f),new Vector3(.063f,.009f,.063f),black);
            tuningMarkMaterial=new Material(Shader.Find("Standard")){name="Radio tuning index",color=new Color(.75f,.73f,.56f)};
            var mark=GameObject.CreatePrimitive(PrimitiveType.Cube);mark.name="Tuning knob index";Destroy(mark.GetComponent<Collider>());
            mark.transform.SetParent(root.transform,false);mark.transform.localPosition=new Vector3(0,.020f,-.017f);mark.transform.localScale=new Vector3(.0035f,.012f,.003f);mark.GetComponent<Renderer>().sharedMaterial=tuningMarkMaterial;
            var font=Resources.Load<Font>("Fonts/DejaVuSansMono");
            var label=new GameObject("Tuning control label");label.transform.SetParent(receiver,false);label.transform.localPosition=new Vector3(.25f,.134f,-.211f);
            var text=label.AddComponent<TextMesh>();text.font=font;text.text="ЧАСТОТА";text.fontSize=64;text.characterSize=.011f*.25f;text.anchor=TextAnchor.MiddleCenter;text.color=new Color(.65f,.67f,.55f);label.GetComponent<Renderer>().sharedMaterial=font.material;
            volume.localPosition=new Vector3(.25f,.205f,-.22f);volume.localScale=new Vector3(.082f,.025f,.082f);
            var face=receiver.Find("Volume dial face");face.localPosition=new Vector3(.25f,.205f,-.247f);face.localScale=new Vector3(.062f,.003f,.062f);
            var index=receiver.Find("Volume dial mark");index.localPosition=new Vector3(.25f,.228f,-.253f);index.localScale=Vector3.one*.8f;
            var volumeLabel=receiver.Find("Receiver label").GetComponent<TextMesh>();volumeLabel.text="ГРОМК.";volumeLabel.characterSize=.011f*.25f;volumeLabel.transform.localPosition=new Vector3(.25f,.267f,-.211f);
        }
        public static Mesh CreateDialMesh()
        {
            var vertices=new List<Vector3>();var triangles=new List<int>();
            for(int i=0;i<=40;i++)
            {
                float x=Mathf.Lerp(-.145f,.143f,i/40f);
                float height=i%8==4?.033f:i%4==0?.024f:i%2==0?.016f:.010f;
                float width=i%4==0?.0017f:.0011f;int n=vertices.Count;
                vertices.Add(new Vector3(x-width/2,-height/2,0));vertices.Add(new Vector3(x+width/2,-height/2,0));
                vertices.Add(new Vector3(x+width/2,height/2,0));vertices.Add(new Vector3(x-width/2,height/2,0));
                triangles.Add(n);triangles.Add(n+2);triangles.Add(n+1);triangles.Add(n);triangles.Add(n+3);triangles.Add(n+2);
            }
            var mesh=new Mesh{name="VHF analogue dial divisions"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        private static void Cylinder(string name,Transform parent,Vector3 position,Vector3 scale,Material material)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=name;Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localRotation=Quaternion.Euler(90,0,0);go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;
        }
        private void OnDestroy(){if(tuningMarkMaterial!=null)Destroy(tuningMarkMaterial);}
        /// <summary>Mechanical band scale; quarter-MHz subdivisions, one mesh, individually aligned major labels.</summary>
        public static Mesh BuildAnalogueScale(Transform receiver, Material ink, Font font)
        {
            var scale = new GameObject("Analogue tuning scale");scale.transform.SetParent(receiver,false);
            scale.transform.localPosition = new Vector3(0,.195f,-.220f);
            var mesh=CreateDialMesh();
            scale.AddComponent<MeshFilter>().sharedMesh=mesh;scale.AddComponent<MeshRenderer>().sharedMaterial=ink;
            for(int i=0;i<5;i++)
            {
                var go=new GameObject("Dial label "+i);go.transform.SetParent(scale.transform,false);
                go.transform.localPosition=new Vector3(Mathf.Lerp(-.145f,.143f,.1f+i*.2f),-.035f,-.005f);
                var label=go.AddComponent<TextMesh>();label.text=(162+i*2).ToString();label.font=font;label.fontSize=64;label.characterSize=.009f*.25f;
                label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;label.color=new Color(.14f,.11f,.06f);
                go.GetComponent<Renderer>().sharedMaterial=font.material;
            }
            var unit=new GameObject("Dial unit");unit.transform.SetParent(scale.transform,false);unit.transform.localPosition=new Vector3(.138f,.023f,-.005f);
            var units=unit.AddComponent<TextMesh>();units.text="МГц";units.font=font;units.fontSize=64;units.characterSize=.006f*.25f;units.anchor=TextAnchor.MiddleRight;units.color=new Color(.14f,.11f,.06f);unit.GetComponent<Renderer>().sharedMaterial=font.material;
            return mesh;
        }
    }
}
