// WeatherAudioSet.cs — بيانات أصوات الطقس في مكان واحد.
// ليه ScriptableObject: الأصوات لازم يكون فيه حاجة بتشاور عليها، وإلا يونتي مش بيدخلها البيلد.
// ملف واحد لكل كلاس — ده شرط إن الـ.asset يتحمّل صح (m_Script بملف id ثابت).

using UnityEngine;

namespace Awlamy.BattleRoyale.Weather
{
    [CreateAssetMenu(menuName = "Awlamy/Weather Audio Set", fileName = "WeatherAudio")]
    public sealed class WeatherAudioSet : ScriptableObject
    {
        [Header("مطر")]
        public AudioClip rainLight;
        public AudioClip rainHeavy;
        public AudioClip rainGutter;

        [Header("ريح وتراب")]
        public AudioClip wind;
        public AudioClip windWhoosh;

        [Header("رعد")]
        public AudioClip thunder01;
        public AudioClip thunder02Storm;

        [Header("مستويات")]
        [Range(0f, 1f)] public float ambienceVolume = 0.55f;
        [Range(0f, 1f)] public float thunderVolume = 0.75f;
    }
}
