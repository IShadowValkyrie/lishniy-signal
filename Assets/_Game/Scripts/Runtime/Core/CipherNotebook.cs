using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Signal.Core
{
    [Serializable] public sealed class CipherRecord
    {
        public string id="",language="",ciphertext="",proofHash="",drawerFocus="";
    }
    /// <summary>Ciphertexts and one-way checks of independent random proof codes. No answers or cipher keys.</summary>
    public static class CipherNotebook
    {
        [Serializable] private sealed class Envelope { public string iv="",ciphertext="",mac=""; }
        [Serializable] private sealed class Catalogue { public int version=0;public CipherRecord[] pages=new CipherRecord[0];public Envelope sealedK5=new Envelope(); }
        private static readonly Dictionary<GameLanguage,Catalogue> catalogues=new Dictionary<GameLanguage,Catalogue>();
        private static Catalogue CatalogueFor(GameLanguage language)
        {
            if(!catalogues.TryGetValue(language,out var catalogue))
            {
                string resource=language==GameLanguage.English?"Settings/SecretNotebookEnglish":"Settings/SecretNotebook";
                var asset=Resources.Load<TextAsset>(resource);
                if(asset==null)throw new InvalidOperationException("Cipher notebook resource missing");
                catalogue=JsonUtility.FromJson<Catalogue>(asset.text);
                if(catalogue.version!=1||catalogue.pages==null||catalogue.pages.Length!=4)throw new InvalidOperationException("Invalid cipher notebook catalogue");
                catalogues.Add(language,catalogue);
            }
            return catalogue;
        }
        public static CipherRecord[] Pages=>CatalogueFor(Localization.Language).pages;
        public static string NormalizeCode(string value,string language="")
        {
            if(string.IsNullOrEmpty(value)||value.Length>512)return "";
            bool english=language=="en";
            var text=new StringBuilder();foreach(char raw in value.ToUpperInvariant())
            {
                char c=raw=='Ё'?'Е':raw;
                if(english?(c>='A'&&c<='Z'):(c>=0x0410&&c<=0x042f))text.Append(c);
            }
            return text.ToString();
        }
        public static bool Matches(CipherRecord page,string input)
        {
            string code=NormalizeCode(input,page?.language);if(page==null||code.Length!=32||page.proofHash==null||page.proofHash.Length!=64)return false;
            using(var sha=SHA256.Create())
            {
                var hash=sha.ComputeHash(Encoding.UTF8.GetBytes(page.id+":"+code));var hex=new StringBuilder(64);foreach(byte b in hash)hex.Append(b.ToString("x2"));
                int difference=0;for(int i=0;i<64;i++)difference|=hex[i]^page.proofHash[i];return difference==0;
            }
        }
        public static bool TryOpenFifth(string input,out CipherRecord record)
        {
            record=null;var pages=Pages;if(!Matches(pages[3],input))return false;
            string code=NormalizeCode(input,pages[3].language);
            try
            {
                byte[] encryption,authentication;
                using(var sha=SHA256.Create()){encryption=sha.ComputeHash(Encoding.UTF8.GetBytes("SignalK5EncryptionV1:"+code));authentication=sha.ComputeHash(Encoding.UTF8.GetBytes("SignalK5AuthenticationV1:"+code));}
                var envelope=CatalogueFor(Localization.Language).sealedK5;var iv=Convert.FromBase64String(envelope.iv);var ciphertext=Convert.FromBase64String(envelope.ciphertext);var tag=Convert.FromBase64String(envelope.mac);
                if(iv.Length!=16||ciphertext.Length==0||ciphertext.Length%16!=0||tag.Length!=32)return false;
                var domain=Encoding.UTF8.GetBytes("Signal.SealedK5.v1\0");var authenticated=new byte[domain.Length+iv.Length+ciphertext.Length];
                Buffer.BlockCopy(domain,0,authenticated,0,domain.Length);Buffer.BlockCopy(iv,0,authenticated,domain.Length,iv.Length);Buffer.BlockCopy(ciphertext,0,authenticated,domain.Length+iv.Length,ciphertext.Length);
                using(var mac=new HMACSHA256(authentication))
                {var expected=mac.ComputeHash(authenticated);int difference=0;for(int i=0;i<32;i++)difference|=expected[i]^tag[i];if(difference!=0)return false;}
                using(var aes=Aes.Create())
                {
                    aes.Key=encryption;aes.IV=iv;aes.Mode=CipherMode.CBC;aes.Padding=PaddingMode.PKCS7;
                    using(var decryptor=aes.CreateDecryptor())record=JsonUtility.FromJson<CipherRecord>(Encoding.UTF8.GetString(decryptor.TransformFinalBlock(ciphertext,0,ciphertext.Length)));
                }
                if(record==null||(record.language=="en")!=(Localization.Language==GameLanguage.English)||record.id!="K5"||record.ciphertext.Length<100||record.proofHash.Length!=64||(record.drawerFocus!="drawer-left"&&record.drawerFocus!="drawer-right")){record=null;return false;}
                return true;
            }
            catch(Exception error) when(error is FormatException||error is CryptographicException||error is ArgumentException){record=null;return false;}
        }
        public static string AchievementName(int page)
        {
            switch(page){case 0:return "К1 / Первый слой";case 1:return "К2 / Второй слой";case 2:return "К3 / Третий слой";case 3:return "К4 / Четвёртый слой";default:return "К5 / Последняя запись";}
        }
    }
}
