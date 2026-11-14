using System;
using UnityEngine;

namespace Signal.Core
{
    /// <summary>Local discovery progress. Smoke tests use an isolated key and remove it on exit.</summary>
    public sealed class DiscoveryCollection : IDisposable
    {
        public const string ConsultantId="special-consultant";
        private readonly string key;
        private readonly bool isolated;
        public bool ConsultantFound { get; private set; }
        private readonly bool[] cipherSolved=new bool[5];
        public CipherRecord FifthRecord { get; private set; }
        public bool FifthNoteFound { get; private set; }
        public int CipherCount { get {int count=0;foreach(bool found in cipherSolved)if(found)count++;return count;} }
        public event Action Found;
        public event Action<string> CipherFound;
        public event Action FifthNoteRevealed;
        public bool CipherSolved(int index) {return index>=0&&index<5&&cipherSolved[index];}
        public DiscoveryCollection(string profileKey=null)
        {
            isolated=Array.IndexOf(Environment.GetCommandLineArgs(),"-signal-smoke-output")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"-signal-cipher-proof-file")>=0;
            key=profileKey ?? (isolated?"Signal.Test.Discovery."+Guid.NewGuid().ToString("N"):"Signal.Discovery.Consultant.v1");
            ConsultantFound=PlayerPrefs.GetInt(key,0)==1;
            for(int i=0;i<5;i++)cipherSolved[i]=PlayerPrefs.GetInt(key+".Cipher."+i,0)==1;
            string saved=PlayerPrefs.GetString(key+".FifthRecord","");
            if(!string.IsNullOrEmpty(saved))try{var record=JsonUtility.FromJson<CipherRecord>(saved);if(record!=null&&record.id=="K5"&&(record.drawerFocus=="drawer-left"||record.drawerFocus=="drawer-right")&&record.proofHash!=null&&record.proofHash.Length==64)FifthRecord=record;}catch(ArgumentException){}
            FifthNoteFound=FifthRecord!=null&&PlayerPrefs.GetInt(key+".FifthNoteFound",0)==1;
        }
        public bool ObserveConsultant()
        {
            if(ConsultantFound)return false;
            ConsultantFound=true;
            PlayerPrefs.SetInt(key,1);PlayerPrefs.Save();
            Found?.Invoke();return true;
        }

        public bool SubmitCipherCode(string id,string input,out bool newlyUnlocked)
        {
            newlyUnlocked=false;int index=id=="K1"?0:id=="K2"?1:id=="K3"?2:id=="K4"?3:id=="K5"?4:-1;
            if(index<0)return false;var record=index==4?FifthRecord:CipherNotebook.Pages[index];
            if(index==4&&!FifthNoteFound)return false;
            if(!CipherNotebook.Matches(record,input))return false;
            if(index==3&&FifthRecord==null)
            {
                if(!CipherNotebook.TryOpenFifth(input,out var fifth))return false;
                FifthRecord=fifth;PlayerPrefs.SetString(key+".FifthRecord",JsonUtility.ToJson(fifth));
            }
            if(cipherSolved[index]){PlayerPrefs.Save();return true;}
            cipherSolved[index]=true;PlayerPrefs.SetInt(key+".Cipher."+index,1);PlayerPrefs.Save();newlyUnlocked=true;CipherFound?.Invoke(id);return true;
        }
        public void RevealFifthNote()
        {
            if(FifthRecord==null||FifthNoteFound)return;FifthNoteFound=true;PlayerPrefs.SetInt(key+".FifthNoteFound",1);PlayerPrefs.Save();FifthNoteRevealed?.Invoke();
        }
        public void ClearIsolatedProgress()
        {
            PlayerPrefs.DeleteKey(key);for(int i=0;i<5;i++)PlayerPrefs.DeleteKey(key+".Cipher."+i);PlayerPrefs.DeleteKey(key+".FifthRecord");PlayerPrefs.DeleteKey(key+".FifthNoteFound");PlayerPrefs.Save();
        }
        public void Dispose(){if(isolated)ClearIsolatedProgress();}
    }
}
