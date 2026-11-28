using System;
using Signal.Core;
using Signal.Persistence;
using Signal.Presentation;
using Signal.Room;
using UnityEngine;
using UnityEngine.Rendering;

namespace Signal.Audio
{
    /// <summary>The CD player has its own spatial source and never retunes the communications receiver.</summary>
    public sealed class DeskMusicPlayer : MonoBehaviour
    {
        [Serializable] private sealed class Track
        {
            public string clip="", title="";
        }

        [Serializable] private sealed class Playlist
        {
            public Track[] tracks=Array.Empty<Track>();
        }

        private static readonly string[] Digits={"abcdef","bc","abdeg","abcdg","bcfg","acdfg","acdefg","abc","abcdefg","abcdfg"};
        private const string ResourcePrefix="Audio/NightShift/";
        private const float DefaultVolume=.45f;
        private StationDirector app;
        private StationRoom room;
        private AudioSource source;
        private Track[] tracks=Array.Empty<Track>();
        private Mesh faceQuad;
        private MeshRenderer[] segments;
        private Transform volumePivot;
        private MeshRenderer lcd;
        private MaterialPropertyBlock glow;
        private StationInteractable toggleHit, nextHit, volumeHit;
        private int index;
        private float volume=DefaultVolume, duck=1, pendingSince;
        private bool requested, started, suspended;

        public int TrackNumber=>tracks.Length==0?0:index+1;
        public int TrackCount=>tracks.Length;
        public string TrackTitle=>tracks.Length==0?"":tracks[index].title;
        public float Volume=>volume;
        public bool Playing=>requested;

        public void Initialize(StationDirector director,StationRoom stationRoom)
        {
            app=director;
            room=stationRoom;
            var catalogue=Resources.Load<TextAsset>(ResourcePrefix+"Playlist");
            if(catalogue!=null)tracks=JsonUtility.FromJson<Playlist>(catalogue.text).tracks;
            if(tracks.Length==0)return;

            var grille=Child("CD audio source",new Vector3(-.074f,.073f,-.112f));
            source=grille.gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.spatialBlend=1;
            source.minDistance=.7f;
            source.maxDistance=5f;
            source.rolloffMode=AudioRolloffMode.Logarithmic;
            source.dopplerLevel=0;
            source.spread=25;
            source.priority=152;
            source.volume=0;
            var filter=grille.gameObject.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency=5600;

            toggleHit=Control("CD play and stop",new Vector3(.014f,.045f,-.121f),new Vector3(.034f,.027f,.009f),
                RoomAction.ToggleCdMusic,"Включить / остановить музыку");
            nextHit=Control("CD next track",new Vector3(.057f,.045f,-.121f),new Vector3(.034f,.027f,.009f),
                RoomAction.NextCdTrack,"Следующий трек");
            volumeHit=Control("CD volume control",new Vector3(.111f,.047f,-.126f),new Vector3(.043f,.044f,.020f),
                RoomAction.CdVolume,"Громкость плеера");

            faceQuad=new Mesh{name="CD face detail quad"};
            faceQuad.vertices=new[]{new Vector3(-.5f,-.5f),new Vector3(-.5f,.5f),new Vector3(.5f,.5f),new Vector3(.5f,-.5f)};
            faceQuad.normals=new[]{Vector3.back,Vector3.back,Vector3.back,Vector3.back};
            faceQuad.triangles=new[]{0,1,2,0,2,3};
            faceQuad.RecalculateBounds();

            segments=new MeshRenderer[14];
            var digitsMaterial=transform.Find("Unlit LCD segments").GetComponent<MeshRenderer>().sharedMaterial;
            for(int digit=0;digit<2;digit++)
            for(int i=0;i<7;i++)
            {
                char segment=(char)('a'+i);
                bool horizontal=segment=='a'||segment=='d'||segment=='g';
                float y=segment=='a'?.009f:segment=='d'?-.009f:segment=='g'?0:segment=='b'||segment=='f'?.0047f:-.0047f;
                float dx=segment=='b'||segment=='c'?.0043f:segment=='e'||segment=='f'?-.0043f:0;
                var corner=new Vector3((digit==0?.034f:.054f)+dx,.097f+y,-.1187f);
                segments[digit*7+i]=Quad(transform,"LCD "+digit+segment,corner,
                    horizontal?new Vector2(.0074f,.0015f):new Vector2(.0015f,.0078f),digitsMaterial);
            }
            volumePivot=Child("CD volume pointer",new Vector3(.111f,.047f,-.1287f));
            Quad(volumePivot,"Painted dial index",new Vector3(0,.012f,0),new Vector2(.0017f,.009f),
                transform.Find("Faded ivory markings").GetComponent<MeshRenderer>().sharedMaterial);
            lcd=transform.Find("Amber LCD filter").GetComponent<MeshRenderer>();
            glow=new MaterialPropertyBlock();
            RefreshPanel();
        }

        private Transform Child(string name,Vector3 position)
        {
            var child=new GameObject(name).transform;
            child.SetParent(transform,false);
            child.localPosition=position;
            return child;
        }

        private StationInteractable Control(string name,Vector3 point,Vector3 size,RoomAction action,string label)
        {
            var child=Child(name,point);
            child.gameObject.AddComponent<BoxCollider>().size=size;
            var interaction=child.gameObject.AddComponent<StationInteractable>();
            interaction.displayName=label;
            interaction.action=action;
            return interaction;
        }

        private MeshRenderer Quad(Transform parent,string name,Vector3 point,Vector2 dimensions,Material material)
        {
            var item=new GameObject(name).transform;
            item.SetParent(parent,false);
            item.localPosition=point;
            item.localScale=new Vector3(dimensions.x,dimensions.y,1);
            item.gameObject.AddComponent<MeshFilter>().sharedMesh=faceQuad;
            var renderer=item.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            return renderer;
        }

        public void Toggle()
        {
            if(source==null)return;
            if(requested){source.Stop();requested=started=suspended=false;RefreshPanel();}
            else Play(index);
        }

        public void NextTrack()
        {
            if(source==null)return;
            int next=(index+1)%tracks.Length;
            if(requested)Play(next);
            else {index=next;RefreshPanel();}
        }

        public bool StepVolume(int direction)
        {
            float next=Mathf.Clamp01(Mathf.Round(volume*20+Math.Sign(direction))/20);
            if(Mathf.Approximately(volume,next))return false;
            volume=next;RefreshPanel();return true;
        }

        private void Play(int start,int sample=0)
        {
            source.Stop();
            requested=started=suspended=false;
            for(int offset=0;offset<tracks.Length;offset++)
            {
                index=(start+offset)%tracks.Length;
                var clip=Resources.Load<AudioClip>(ResourcePrefix+tracks[index].clip);
                if(clip==null)continue;
                source.clip=clip;
                source.Play();
                if(offset==0&&sample>0)source.timeSamples=Mathf.Clamp(sample,0,clip.samples-1);
                requested=true;
                pendingSince=Time.unscaledTime;
                break;
            }
            RefreshPanel();
        }

        private void RefreshPanel()
        {
            string number=(index+1).ToString("00");
            for(int digit=0;digit<2;digit++)
            {
                string active=requested?Digits[number[digit]-'0']:"g";
                for(int segment=0;segment<7;segment++)
                    segments[digit*7+segment].enabled=active.IndexOf((char)('a'+segment))>=0;
            }
            volumePivot.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(130,-130,volume));
            glow.SetColor("_EmissionColor",requested?new Color(.51f,.24f,.055f):new Color(.065f,.032f,.008f));
            lcd.SetPropertyBlock(glow);
            toggleHit.prompt=nextHit.prompt=TrackTitle;
            volumeHit.prompt=Localization.Text("Прокрутите колёсико")+" · "+Mathf.RoundToInt(volume*100)+" %";
        }

        private void Update()
        {
            if(!requested)return;
            bool pause=app.IsPaused||app.UI.IsEndingVisible;
            if(pause!=suspended)
            {
                suspended=pause;
                if(pause)source.Pause();
                else {source.UnPause();pendingSince=Time.unscaledTime;}
            }
            if(pause)return;
            bool onRadio=app.Investigation?.Current!=null&&room.ReceiverOn&&room.Radio.OnGroupFrequency&&
                !app.UI.IsAuditOpen&&room.CurrentFocus!="journal";
            duck=Mathf.MoveTowards(duck,onRadio?.20f:1f,Time.unscaledDeltaTime*(onRadio?7f:2f));
            source.volume=app.Preferences.Volume*volume*duck*.82f;
            if(source.isPlaying){started=true;return;}
            if(started)NextTrack();
            else if(Time.unscaledTime-pendingSince>4)
            {
                Debug.LogWarning("CD audio did not start: "+tracks[index].clip);
                Toggle();
            }
        }

        public void Capture(ShiftSnapshot snapshot)
        {
            snapshot.hasCdSettings=true;
            snapshot.cdTrack=index;
            snapshot.cdVolume=volume;
            snapshot.cdPlaying=requested;
            snapshot.cdSample=requested?source.timeSamples:0;
        }

        public void Restore(ShiftSnapshot snapshot)
        {
            if(source==null)return;
            index=snapshot.hasCdSettings?Mathf.Clamp(snapshot.cdTrack,0,tracks.Length-1):0;
            volume=snapshot.hasCdSettings?Mathf.Clamp01(snapshot.cdVolume):DefaultVolume;
            if(snapshot.hasCdSettings&&snapshot.cdPlaying)Play(index,snapshot.cdSample);
            else {source.Stop();requested=started=suspended=false;RefreshPanel();}
        }

        private void OnDestroy()
        {
            if(faceQuad!=null)Destroy(faceQuad);
        }
    }
}
