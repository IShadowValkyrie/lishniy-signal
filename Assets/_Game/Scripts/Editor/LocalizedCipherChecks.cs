using System;
using System.IO;
using Signal.Core;
using UnityEngine;
namespace Signal.Editor
{
    /// <summary>Opaque author proofs are loaded externally; no answers or keys belong in test fixtures.</summary>
    public static class LocalizedCipherChecks
    {
        [Serializable] private sealed class Proof {public string id="",code="";}
        [Serializable] private sealed class Pack {public Proof[] ru=Array.Empty<Proof>(),en=Array.Empty<Proof>();}
        public static string ProofPath
        {get{var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-signal-localized-cipher-proofs");return i>=0&&i+1<args.Length?args[i+1]:null;}}
        private static void Check(bool value,string message){if(!value)throw new InvalidOperationException("Localized cipher check: "+message);}
        public static void Run(StationDirector app)
        {
            var data=JsonUtility.FromJson<Pack>(File.ReadAllText(ProofPath));Check(data.ru.Length==5&&data.en.Length==5,"Expected two external proof sets");
            var progress=app.Discoveries;Check(progress.CipherCount==0,"Expected isolated profile");
            Localization.SetLanguage(GameLanguage.Russian);string russian=CipherNotebook.Pages[0].ciphertext;
            for(int i=0;i<4;i++)
            {
                Check(!progress.SubmitCipherCode("K"+(i+1),data.en[i].code,out _),"English proof accepted by Russian record");
                Check(progress.SubmitCipherCode("K"+(i+1),data.ru[i].code,out bool fresh)&&fresh,"Russian proof rejected");
            }
            var ruFifth=progress.FifthRecord;Check(ruFifth!=null&&!progress.FifthNoteFound,"Russian K4 bypassed finding K5");progress.RevealFifthNote();
            Check(progress.SubmitCipherCode("K5",data.ru[4].code,out bool last)&&last,"Russian K5 rejected");
            Localization.SetLanguage(GameLanguage.English);Check(CipherNotebook.Pages[0].ciphertext!=russian,"English record is not independent");
            Check(progress.FifthRecord==null&&!progress.FifthNoteFound,"Russian permit unlocked English note");
            for(int i=0;i<4;i++)
            {
                Check(!progress.SubmitCipherCode("K"+(i+1),data.ru[i].code,out _),"Russian proof accepted by English record");
                Check(progress.SubmitCipherCode("K"+(i+1),data.en[i].code.ToLowerInvariant().Insert(16," "),out bool fresh)&&!fresh,"English proof normalization or shared achievement failed");
            }
            Check(progress.FifthRecord!=null&&progress.FifthRecord.language=="en"&&progress.FifthRecord.ciphertext!=ruFifth.ciphertext,"Independent English sealed K5 missing");
            Check(!progress.SubmitCipherCode("K5",data.en[4].code,out _),"English K5 finding bypassed");progress.RevealFifthNote();
            Check(progress.SubmitCipherCode("K5",data.en[4].code,out bool again)&&!again&&progress.CipherCount==5,"Expected five shared achievements");
            Localization.SetLanguage(GameLanguage.Russian);Check(progress.FifthRecord==ruFifth&&progress.FifthNoteFound,"Locale switch replaced Russian note");
            Localization.SetLanguage(GameLanguage.English);Check(progress.FifthRecord.language=="en"&&progress.FifthNoteFound,"Locale switch lost English note");
            // A fresh object restores both separate ciphertext caches; achievements remain shared.
            var probeKey="Signal.Test.Bilingual."+Guid.NewGuid().ToString("N");var first=new DiscoveryCollection(probeKey);
            try
            {
                foreach(var language in new[]{GameLanguage.Russian,GameLanguage.English})
                {
                    Localization.SetLanguage(language);var proofs=language==GameLanguage.English?data.en:data.ru;
                    Check(first.SubmitCipherCode("K4",proofs[3].code,out _),"Persistent permit failed");first.RevealFifthNote();
                }
                var restored=new DiscoveryCollection(probeKey);
                try
                {
                    foreach(var language in new[]{GameLanguage.Russian,GameLanguage.English}){Localization.SetLanguage(language);Check(restored.FifthRecord!=null&&restored.FifthNoteFound,"Locale cache was not persisted");}
                }
                finally{restored.ClearIsolatedProgress();restored.Dispose();}
            }
            finally{first.ClearIsolatedProgress();first.Dispose();}
            Localization.SetLanguage(GameLanguage.English);
            Debug.Log("SIGNAL LOCALIZED CIPHERS PASS: separate RU/EN records and envelopes, proof normalization, cross-locale rejection, independent K5 permits and persistent caches, five shared achievements.");
        }
    }
}
