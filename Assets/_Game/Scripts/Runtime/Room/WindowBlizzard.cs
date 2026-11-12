using UnityEngine;
using UnityEngine.Rendering;

namespace Signal.Room
{
    /// <summary>Exterior-only weather layers behind the window frame; never a camera/monitor filter.</summary>
    public sealed class WindowBlizzard : MonoBehaviour
    {
        public float Intensity { get; private set; }
        public float AnimationTime { get; private set; }
        private float target=.05f;
        private ParticleSystem nearSnow, farSnow;
        private Material veilMaterial;
        private Mesh veilMesh;
        private static readonly int StrengthId=Shader.PropertyToID("_Strength"), ClockId=Shader.PropertyToID("_WeatherClock");

        public void Initialize(ParticleSystem snow)
        {
            nearSnow=snow;
            var far=new GameObject("Fine snow beyond window");far.transform.SetParent(transform,false);far.transform.localPosition=new Vector3(0,2.4f,3.96f);
            farSnow=far.AddComponent<ParticleSystem>();farSnow.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            farSnow.useAutoRandomSeed=false;farSnow.randomSeed=61025;
            var main=farSnow.main;main.loop=true;main.prewarm=true;main.duration=2;main.startLifetime=1.8f;main.startSpeed=0;
            main.startSize=new ParticleSystem.MinMaxCurve(.006f,.016f);main.startColor=new Color(.73f,.83f,.93f,.65f);main.maxParticles=480;main.simulationSpace=ParticleSystemSimulationSpace.World;
            var shape=farSnow.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(6.8f,2.0f,.02f);
            var velocity=farSnow.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.z=0;
            var renderer=far.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=nearSnow.GetComponent<ParticleSystemRenderer>().sharedMaterial;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            var veil=new GameObject("Drifting snow veil outside window");veil.transform.SetParent(transform,false);veil.transform.localPosition=new Vector3(0,2.4f,4.04f);
            veilMesh=new Mesh {name="Exterior snow veil"};
            veilMesh.vertices=new[]{new Vector3(-3.4f,-1.2f,0),new Vector3(3.4f,-1.2f,0),new Vector3(3.4f,1.2f,0),new Vector3(-3.4f,1.2f,0)};
            veilMesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};veilMesh.triangles=new[]{0,2,1,0,3,2};veilMesh.RecalculateNormals();veilMesh.RecalculateBounds();
            veil.AddComponent<MeshFilter>().sharedMesh=veilMesh;
            veilMaterial=new Material(Resources.Load<Shader>("Shaders/Blizzard")){name="Exterior-only snow haze"};
            var haze=veil.AddComponent<MeshRenderer>();haze.sharedMaterial=veilMaterial;haze.shadowCastingMode=ShadowCastingMode.Off;haze.receiveShadows=false;
            ApplyParticles();farSnow.Play();
        }
        public void SetStrength(float value){target=Mathf.Clamp01(value);}
        private void ApplyParticles()
        {
            float t=Intensity;
            var main=nearSnow.main;main.maxParticles=420;main.startLifetime=Mathf.Lerp(8,3,t);
            main.startSize=new ParticleSystem.MinMaxCurve(.012f,.036f);main.startColor=Color.Lerp(new Color(.63f,.76f,.87f,.6f),new Color(.84f,.91f,.98f,.95f),t);
            var shape=nearSnow.shape;shape.scale=new Vector3(7.4f,1,.10f);
            var emission=nearSnow.emission;emission.rateOverTime=Mathf.Lerp(10,150,t);
            var velocity=nearSnow.velocityOverLifetime;velocity.x=Mathf.Lerp(-.12f,-1.7f,t);velocity.y=Mathf.Lerp(-.45f,-1.15f,t);velocity.z=0;
            var farEmission=farSnow.emission;farEmission.rateOverTime=Mathf.Lerp(2,190,t);
            var farVelocity=farSnow.velocityOverLifetime;farVelocity.x=Mathf.Lerp(-.3f,-1.1f,t);farVelocity.y=Mathf.Lerp(-.12f,-.55f,t);
            veilMaterial.SetFloat(StrengthId,Mathf.SmoothStep(0,.55f,t));
        }
        private void Update()
        {
            if(nearSnow==null || Time.deltaTime==0)return;
            float value=Mathf.MoveTowards(Intensity,target,Time.deltaTime*.45f);
            if(!Mathf.Approximately(value,Intensity)){Intensity=value;ApplyParticles();}
            AnimationTime+=Time.deltaTime;veilMaterial.SetFloat(ClockId,AnimationTime);
        }
        private void OnDestroy()
        {
            if(veilMaterial!=null)Destroy(veilMaterial);
            if(veilMesh!=null)Destroy(veilMesh);
        }
    }
}
