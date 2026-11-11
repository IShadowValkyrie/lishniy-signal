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
        public bool ConsultantPending { get; private set; }
        public event Action Found;
        public DiscoveryCollection(string profileKey=null)
        {
            isolated=Array.IndexOf(Environment.GetCommandLineArgs(),"-signal-smoke-output")>=0;
            key=profileKey ?? (isolated?"Signal.Test.Discovery."+Guid.NewGuid().ToString("N"):"Signal.Discovery.Consultant.v1");
            ConsultantFound=PlayerPrefs.GetInt(key,0)==1;
        }
        public bool ObserveConsultant()
        {
            if(ConsultantFound||ConsultantPending)return false;
            ConsultantPending=true;return true;
        }
        public bool CompleteSession(bool notify=true)
        {
            if(!ConsultantPending)return false;
            ConsultantPending=false;
            if(ConsultantFound)return false;
            ConsultantFound=true;PlayerPrefs.SetInt(key,1);PlayerPrefs.Save();if(notify)Found?.Invoke();return true;
        }
        public void Dispose(){if(isolated){PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();}}
    }
}
