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
            go.transform.localPosition=new Vector3(.18f,.27f,-.338f);
            var font=Resources.Load<Font>("Fonts/DejaVuSansMono");
            var text=go.AddComponent<TextMesh>();text.text="ЖУРНАЛ АУДИТА →";text.font=font;text.fontSize=64;text.characterSize=.013f*.25f;
            text.anchor=TextAnchor.MiddleCenter;text.color=new Color(.38f,.67f,.59f);
            go.GetComponent<MeshRenderer>().sharedMaterial=font.material;
            go.AddComponent<BoxCollider>().size=new Vector3(.34f,.055f,.018f);
            var button=go.AddComponent<StationInteractable>();button.action=RoomAction.OpenAudit;button.displayName="Журнал аудита";button.prompt="Открыть записи радиообмена";
        }
    }
}
