using Signal.Core;
using UnityEngine;

namespace Signal.Room
{
    /// <summary>Connects manual tuning to the terminal and audio without altering the transcript.</summary>
    public sealed class StationReception : MonoBehaviour
    {
        private StationRoom room;
        private StationDirector app;
        private Material display;
        private TextMesh footer;
        private static readonly int ReceptionId=Shader.PropertyToID("_Reception");
        public void Initialize(StationRoom room,StationDirector app)
        {
            this.room=room;this.app=app;
            var terminal=room.transform.Find("Instruments/Radio terminal");
            display=terminal.GetComponentInChildren<MonitorSurface>().GetComponent<Renderer>().sharedMaterial;
            footer=terminal.Find("Screen footer").GetComponent<TextMesh>();
            room.Radio.Changed+=Refresh;app.StateChanged+=Refresh;Refresh();
        }
        private void Refresh()
        {
            bool manual=app.Stage==AppStage.Room;
            bool received=!manual || room.Radio.OnGroupFrequency;
            display.SetFloat(ReceptionId,received?1:0);
            if(manual)
            {
                string caption=room.Radio.IsEmergency?"АВАРИЙНЫЙ / DW":"РАБОЧИЙ / DW";
                if(!received)caption+=" · ШУМ";
                LocalizedWorldLabel.Set(footer,caption);
                app.Sound.SetReceiver(room.ReceiverOn);
            }
            app.Sound.SetTuningNoise(manual && !received);
        }
        private void OnDestroy()
        {
            if(room!=null && room.Radio!=null)room.Radio.Changed-=Refresh;
            if(app!=null){app.StateChanged-=Refresh;app.Sound.SetTuningNoise(false);}
        }
    }
}
