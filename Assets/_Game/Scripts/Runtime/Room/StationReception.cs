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
        private readonly TextMesh[] indices=new TextMesh[4];
        private static readonly int ReceptionId=Shader.PropertyToID("_Reception");
        public void Initialize(StationRoom room,StationDirector app)
        {
            this.room=room;this.app=app;
            var terminal=room.transform.Find("Instruments/Radio terminal");
            display=terminal.GetComponentInChildren<MonitorSurface>().GetComponent<Renderer>().sharedMaterial;
            footer=terminal.Find("Screen footer").GetComponent<TextMesh>();
            foreach(var label in terminal.GetComponentsInChildren<TextMesh>(true))
                if(label.name=="Channel index" && int.TryParse(label.text,out int slot) && slot>=1 && slot<=4)indices[slot-1]=label;
            room.Radio.Changed+=Refresh;app.StateChanged+=Refresh;Refresh();
        }
        private void Refresh()
        {
            bool manual=app.Stage==AppStage.Room;
            bool received=!manual || room.Radio.OnGroupFrequency;
            display.SetFloat(ReceptionId,received?1:0);
            if(manual)
            {
                footer.text=room.Radio.IsEmergency?"АВАРИЙНЫЙ / DW":"РАБОЧИЙ / DW";
                if(!received)footer.text+=" · ШУМ";
                var contacts=display.GetVector("_Contacts");
                for(int i=0;i<4;i++)if(indices[i]!=null)indices[i].gameObject.SetActive(received && contacts[i]>.03f);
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
