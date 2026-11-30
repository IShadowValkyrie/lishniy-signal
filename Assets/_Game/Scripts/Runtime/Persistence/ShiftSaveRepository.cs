using Signal.Core;
using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Signal.Room;
using UnityEngine;

namespace Signal.Persistence
{
    /// <summary>Versioned local slot: validate before applying, atomic replacement and one fallback copy.</summary>
    public sealed class ShiftSaveRepository
    {
        public string Path { get; }
        public ShiftSnapshot Latest { get; private set; }
        public bool HasSave => Latest!=null;
        public bool RecoveredBackup { get; private set; }
        public bool HasReadError { get; private set; }
        private static string scriptHash;
        private static Signal.Narrative.IntroBeat[] beats;
        public static string ScriptHash
        {
            get
            {
                if(scriptHash==null)
                {
                    string source=StoryAsset.Read("Settings/IntroScript");
                    beats=JsonUtility.FromJson<Signal.Narrative.IntroScript>(source).beats;
                    using(var hash=SHA256.Create())scriptHash=Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(source)));
                }
                return scriptHash;
            }
        }
        public ShiftSaveRepository(string path){Path=System.IO.Path.GetFullPath(path);Reload();}
        public void Reload()
        {
            Latest=Read(Path);RecoveredBackup=false;
            HasReadError=Latest==null&&File.Exists(Path);
            if(Latest==null){Latest=Read(Path+".bak");RecoveredBackup=Latest!=null;}
        }
        public bool Write(ShiftSnapshot snapshot)
        {
            string temporary=Path+".tmp";
            try
            {
                snapshot.savedUtc=DateTime.UtcNow.ToString("O");snapshot.introScript=ScriptHash;
                string json=JsonUtility.ToJson(snapshot);
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
                using(var stream=new FileStream(temporary,FileMode.Create,FileAccess.Write,FileShare.None))
                {
                    byte[] bytes=Encoding.UTF8.GetBytes(json);stream.Write(bytes,0,bytes.Length);stream.Flush(true);
                }
                if(File.Exists(Path))File.Replace(temporary,Path,Path+".bak");else File.Move(temporary,Path);
                Latest=snapshot;HasReadError=false;RecoveredBackup=false;return true;
            }
            catch(Exception error) when(error is IOException||error is UnauthorizedAccessException)
            {Debug.LogWarning("Shift save failed: "+error.Message);return false;}
            finally{try{if(File.Exists(temporary))File.Delete(temporary);}catch(IOException){}catch(UnauthorizedAccessException){}}
        }
        private static ShiftSnapshot Read(string path)
        {
            try
            {
                if(!File.Exists(path)||new FileInfo(path).Length>32*1024*1024)return null;
                var save=JsonUtility.FromJson<ShiftSnapshot>(File.ReadAllText(path));
                if(save==null||save.version!=1||save.introScript!=ScriptHash||save.beat<0||save.beat>=beats.Length)return null;
                if(float.IsNaN(save.beatElapsed)||float.IsInfinity(save.beatElapsed)||save.beatElapsed<0||save.beatElapsed>beats[save.beat].seconds+.1f)return null;
                if(float.IsNaN(save.curtain)||save.curtain<0||save.curtain>1)return null;
                if(double.IsNaN(save.radioTime)||double.IsInfinity(save.radioTime)||save.radioTime<0||save.radioTime>31536000)return null;
                if(save.spread<ExpeditionJournal.FirstSpread||save.spread>ExpeditionJournal.LastSpread||save.speakingSlot< -1||save.speakingSlot>3)return null;
                if(save.mimic!=null&&!Signal.Narrative.MimicInvestigation.Valid(save.mimic))return null;
                if(float.IsNaN(save.cdVolume)||float.IsInfinity(save.cdVolume)||save.cdVolume<0||save.cdVolume>1||
                    save.cdTrack<0||save.cdSample<0)return null;
                // Older saves may point at the photographs that are temporarily removed.
                if(save.focus=="family-photo"||save.focus=="fishing-photo"||save.focus=="party-photo")save.focus="desk";
                string[] foci={"desk","map","camera","communications","radio","journal","checklist","drawer-left","drawer-right","restricted-file","incident-board","zone-plan","chess","family-photo","fishing-photo","party-photo","station-shelves","mountain-sketch","ridge-sketch","antenna-sketch","cd-player"};
                if(Array.IndexOf(foci,save.focus)<0||save.transmissions==null||save.transmissions.Length>10000||save.ink==null||save.ink.Length>48)return null;
                float minimum=save.emergency?151:161;
                if(float.IsNaN(save.frequency)||save.frequency<minimum||save.frequency>minimum+10)return null;
                foreach(var entry in save.transmissions)
                    if(entry==null||entry.slot< -1||entry.slot>3||entry.time==null||entry.source==null||entry.text==null||entry.text.Length>20000||entry.template!=null&&entry.template.Length>20000||entry.tokens!=null&&(entry.tokens.Length>30||Array.Exists(entry.tokens,t=>t==null||t.Length>100)))return null;
                var leaves=new System.Collections.Generic.HashSet<int>();
                foreach(var ink in save.ink)
                {
                    if(ink==null||ink.leaf<0||ink.leaf>=48||!leaves.Add(ink.leaf)||ink.compressed==null||ink.compressed.Length>600000)return null;
                    ink.pixels=DecodeInk(ink.compressed);
                }
                return save;
            }
            catch(Exception error) when(error is IOException||error is UnauthorizedAccessException||error is ArgumentException||error is FormatException||error is InvalidDataException)
            {return null;}
        }
        public static string EncodeInk(byte[] pixels)
        {
            using(var buffer=new MemoryStream())
            {
                using(var gzip=new GZipStream(buffer,System.IO.Compression.CompressionLevel.Fastest,true))gzip.Write(pixels,0,pixels.Length);
                return Convert.ToBase64String(buffer.ToArray());
            }
        }
        private static byte[] DecodeInk(string encoded)
        {
            var pixels=new byte[JournalInkPage.Width*JournalInkPage.Height];
            using(var buffer=new MemoryStream(Convert.FromBase64String(encoded)))
            using(var gzip=new GZipStream(buffer,CompressionMode.Decompress))
            {
                int offset=0,count;
                while(offset<pixels.Length&&(count=gzip.Read(pixels,offset,pixels.Length-offset))>0)offset+=count;
                if(offset!=pixels.Length||gzip.ReadByte()!=-1)throw new InvalidDataException("Invalid notebook mask size");
            }
            return pixels;
        }
    }
}
