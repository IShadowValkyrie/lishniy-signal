using UnityEngine;

namespace Signal.Room
{
    /// <summary>Readable room details, independent of story and reception logic.</summary>
    public static class RoomInspectionDetails
    {
        public static void Prepare(StationRoom room)
        {
            var note=room.transform.Find("Room props/Cabinet door/Routine checklist");
            if(note!=null)
            {
                var hitArea=new GameObject("Checklist hit area");hitArea.transform.SetParent(note,false);
                var collider=hitArea.AddComponent<BoxCollider>();collider.size=new Vector3(.23f,.28f,.018f);
                var interaction=note.gameObject.AddComponent<StationInteractable>();
                interaction.action=RoomAction.FocusChecklist;interaction.displayName="Памятка перед сменой";interaction.prompt="Нажмите, чтобы прочитать";
            }
            var map=room.transform.Find("Instruments/Map terminal");
            // The artist texture already contains the base symbol and all numbered landmarks.
            var display=map.GetComponentInChildren<MonitorSurface>().GetComponent<Renderer>();
            var footer=map.Find("Screen footer");
            var artistMap=Resources.Load<Texture2D>(MonitorTextureFactory.ArtistMapResource);
            bool useArtistMap=artistMap!=null && display.sharedMaterial.mainTexture==artistMap;
            footer.gameObject.SetActive(!useArtistMap);
            if(useArtistMap)return;
            footer.GetComponent<TextMesh>().text="СЕВЕР-7 · СХЕМА УЧАСТКА";
            var label=new GameObject("Base annotation");label.transform.SetParent(map,false);
            // Keep the label tied to the same fixed station landmark as the texture marker.
            var baseNode=MonitorTextureFactory.FallbackBaseNode;
            label.transform.localPosition=new Vector3((baseNode.x-.5f)*.745f,(baseNode.y+.07f-.5f)*.55875f+.03f,-.338f);
            var font=Resources.Load<Font>("Fonts/DejaVuSansMono");var text=label.AddComponent<TextMesh>();
            text.font=font;text.fontSize=64;text.characterSize=.018f*.25f;text.anchor=TextAnchor.MiddleCenter;
            text.text="БАЗА";text.color=new Color(.72f,.86f,.80f);label.GetComponent<MeshRenderer>().sharedMaterial=font.material;
        }
    }
}
