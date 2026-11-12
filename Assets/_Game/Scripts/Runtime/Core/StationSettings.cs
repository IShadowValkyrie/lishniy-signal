using UnityEngine;

namespace Signal.Core
{
    [CreateAssetMenu(menuName = "Лишний сигнал/Station settings")]
    public sealed class StationSettings : ScriptableObject
    {
        [Header("Presentation")]
        public string gameTitle = "ЛИШНИЙ СИГНАЛ";
        public string teamName = "ЯкудзаGames";
        [Range(0.3f, 8f)] public float splashSeconds = 3.8f;
        [Range(0.5f, 12f)] public float arrivalSeconds = 5.5f;
        [Range(40f, 90f)] public float fieldOfView = 57f;
        [Header("Room")]
        public Color wall = new Color(0.28f, 0.26f, 0.21f);
        public Color metal = new Color(0.16f, 0.19f, 0.20f);
        public Color wood = new Color(0.28f, 0.15f, 0.075f);
        public Color warmLight = new Color(1f, 0.80f, 0.57f);
        public Color screenLight = new Color(0.35f, 0.70f, 0.65f);

        [Header("Lighting")]
        [Range(0, 8)] public float deskLampIntensity = 3f;
        [Range(0, 2)] public float deskBounceIntensity = .5f;
        [Range(0, 2)] public float windowFillIntensity = .95f;
        [Range(0, 2)] public float ceilingFillIntensity = .65f;
        [Range(0, 2)] public float screenBounceIntensity = .24f;

        private void OnValidate()
        {
            splashSeconds = Mathf.Clamp(splashSeconds, .3f, 8f);
            arrivalSeconds = Mathf.Clamp(arrivalSeconds, .5f, 12f);
            fieldOfView = Mathf.Clamp(fieldOfView, 40f, 90f);
        }
    }
}
