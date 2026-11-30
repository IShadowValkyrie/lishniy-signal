using UnityEngine;

namespace Signal.Room
{
    public enum RoomAction { FocusMap, FocusCamera, FocusRadio, FocusJournal, ToggleLamp, ToggleMonitors, ToggleExterior, ToggleReceiver, PreviousDossier, NextDossier, FocusCommunications, OpenAudit, TuneFrequency, FocusChecklist, ToggleDrawer, FocusRestrictedFile, FocusIncidentBoard, FocusZonePlan, FocusChess, FocusFamilyPhoto, FocusFishingPhoto, FocusPartyPhoto, OpenCipherNote, FocusStationShelves, FocusMountainSketch, FocusRidgeSketch, FocusAntennaSketch, FocusCdPlayer, ToggleCdMusic, NextCdTrack, CdVolume, FocusMonitorNote }

    public sealed class StationInteractable : MonoBehaviour
    {
        public RoomAction action;
        public string displayName;
        public string prompt = "Нажмите левую кнопку мыши";
    }
}
