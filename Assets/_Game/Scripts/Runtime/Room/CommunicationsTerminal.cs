using UnityEngine;

namespace Signal.Room
{
    /// <summary>World-space shortcut and independent target for the communications monitor.</summary>
    public static class CommunicationsTerminal
    {
        public static void Prepare(StationRoom room)
        {
            var monitor=room.transform.Find("Instruments/Radio terminal");
            var interaction=monitor.GetComponent<StationInteractable>();
            interaction.action=RoomAction.FocusCommunications;interaction.displayName="Терминал связи";interaction.prompt="Нажмите, чтобы приблизить монитор";
            if(monitor.Find("Audit shortcut")!=null)return;
            var go=new GameObject("Audit shortcut");go.transform.SetParent(monitor,false);
            var heading=monitor.Find("Screen heading").GetComponent<TextMesh>();
            go.transform.localPosition=new Vector3(.335f,heading.transform.localPosition.y,heading.transform.localPosition.z);
            var font=heading.font;
            var text=go.AddComponent<TextMesh>();text.text="ЖУРНАЛ АУДИТА →";text.font=font;text.fontSize=heading.fontSize;text.characterSize=heading.characterSize;
            text.anchor=TextAnchor.MiddleRight;text.alignment=TextAlignment.Right;text.color=heading.color;
            go.GetComponent<MeshRenderer>().sharedMaterial=font.material;
            var collider=go.AddComponent<BoxCollider>();collider.size=new Vector3(.49f,.065f,.018f);collider.center=new Vector3(-.245f,0,0);
            var button=go.AddComponent<StationInteractable>();button.action=RoomAction.OpenAudit;button.displayName="Журнал аудита";button.prompt="Открыть записи радиообмена";
        }
    }
}
