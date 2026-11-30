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
        private readonly CipherRecord[] fifthRecords=new CipherRecord[2];
        private readonly bool[] fifthNotesFound=new bool[2];
        private int LocaleIndex=>Localization.Language==GameLanguage.English?1:0;
        private string LocaleSuffix=>LocaleIndex==1?".English":"";
        public CipherRecord FifthRecord=>fifthRecords[LocaleIndex];
        public bool FifthNoteFound=>fifthNotesFound[LocaleIndex];
        public int CipherCount { get {int count=0;foreach(bool found in cipherSolved)if(found)count++;return count;} }
        public event Action Found;
        public event Action<string> CipherFound;
        public event Action FifthNoteRevealed;
        public bool CipherSolved(int index) {return index>=0&&index<5&&cipherSolved[index];}
        public DiscoveryCollection(string profileKey=null)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            isolated=Array.IndexOf(Environment.GetCommandLineArgs(),"-signal-beresta-output")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"-signal-power-output")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"-signal-smoke-output")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"-signal-cipher-proof-file")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"-signal-ambient-output")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"-signal-localized-cipher-proofs")>=0;
#endif
            key=profileKey ?? (isolated?"Signal.Test.Discovery."+Guid.NewGuid().ToString("N"):"Signal.Discovery.Consultant.v1");
            ConsultantFound=PlayerPrefs.GetInt(key,0)==1;
            for(int i=0;i<5;i++)cipherSolved[i]=PlayerPrefs.GetInt(key+".Cipher."+i,0)==1;
            for(int locale=0;locale<2;locale++)
            {
                string suffix=locale==1?".English":"";
                string saved=PlayerPrefs.GetString(key+suffix+".FifthRecord","");
                if(!string.IsNullOrEmpty(saved))try
                {
                    var record=JsonUtility.FromJson<CipherRecord>(saved);
                    if(record!=null&&(record.language=="en")== (locale==1)&&record.id=="K5"&&(record.drawerFocus=="drawer-left"||record.drawerFocus=="drawer-right")&&record.proofHash!=null&&record.proofHash.Length==64)fifthRecords[locale]=record;
                }catch(ArgumentException){}
                fifthNotesFound[locale]=fifthRecords[locale]!=null&&PlayerPrefs.GetInt(key+suffix+".FifthNoteFound",0)==1;
            }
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
                fifthRecords[LocaleIndex]=fifth;PlayerPrefs.SetString(key+LocaleSuffix+".FifthRecord",JsonUtility.ToJson(fifth));
            }
            if(cipherSolved[index]){PlayerPrefs.Save();return true;}
            cipherSolved[index]=true;PlayerPrefs.SetInt(key+".Cipher."+index,1);PlayerPrefs.Save();newlyUnlocked=true;CipherFound?.Invoke(id);return true;
        }
        public void RevealFifthNote()
        {
            if(FifthRecord==null||FifthNoteFound)return;fifthNotesFound[LocaleIndex]=true;PlayerPrefs.SetInt(key+LocaleSuffix+".FifthNoteFound",1);PlayerPrefs.Save();FifthNoteRevealed?.Invoke();
        }
        public void ClearIsolatedProgress()
        {
            PlayerPrefs.DeleteKey(key);for(int i=0;i<5;i++)PlayerPrefs.DeleteKey(key+".Cipher."+i);for(int locale=0;locale<2;locale++){string suffix=locale==1?".English":"";PlayerPrefs.DeleteKey(key+suffix+".FifthRecord");PlayerPrefs.DeleteKey(key+suffix+".FifthNoteFound");}PlayerPrefs.Save();
        }
        public void Dispose(){if(isolated)ClearIsolatedProgress();}
    }
}
