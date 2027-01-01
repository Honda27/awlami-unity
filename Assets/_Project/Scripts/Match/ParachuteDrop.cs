// ParachuteDrop.cs — الهبوط بالمظلة أول الماتش، على أساس مانح parachute-simulation.
// المانح سكربتات تحكم طيارة/مظلة في مشهد ديمو، مش نظام جاهز — فالتوصيل هنا:
// بنرفع اللاعب المحلي وننزّله بسرعة ثابتة مع مظلة بصرية، وبنسجل بداية ونهاية.
//
// سطور التحقق: PARA_START h=… · PARA_TICK · PARA_LAND h=…

using System.Collections;
using UnityEngine;

namespace Awlamy.Match
{
    public sealed class ParachuteDrop : MonoBehaviour
    {
        public static ParachuteDrop Instance { get; private set; }

        [SerializeField] float _startHeight = 55f;
        [SerializeField] float _fallSpeed = 7f;
        [SerializeField] float _maxSeconds = 14f;

        Transform _canopy;
        bool _running;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("ParachuteDrop");
            Instance = go.AddComponent<ParachuteDrop>();
            DontDestroyOnLoad(go);
        }

        // بينده من MatchManager أول الماتش، أو يدوياً من قائمة Awlamy
        public void Begin(Transform player)
        {
            if (_running) { Debug.Log("PARA_SKIP already_running"); return; }
            if (player == null) { Debug.Log("PARA_SKIP no_player"); return; }
            StartCoroutine(Drop(player));
        }

        IEnumerator Drop(Transform player)
        {
            _running = true;
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            var start = player.position;
            player.position = new Vector3(start.x, _startHeight, start.z);
            Debug.Log($"PARA_START h={player.position.y:F1} player={player.name}");

            BuildCanopy(player);

            float t = 0f;
            while (t < _maxSeconds && player != null && player.position.y > 1.2f)
            {
                player.position += Vector3.down * (_fallSpeed * Time.deltaTime);
                t += Time.deltaTime;
                if (Mathf.Repeat(t, 1f) < Time.deltaTime) Debug.Log($"PARA_TICK t={t:F1} h={player.position.y:F1}");
                yield return null;
            }

            if (player != null)
            {
                var p = player.position; p.y = Mathf.Max(0.1f, p.y);
                player.position = p;
                if (cc != null) cc.enabled = true;
                Debug.Log($"PARA_LAND h={player.position.y:F2} seconds={t:F1}");
            }

            if (_canopy != null) Destroy(_canopy.gameObject);
            _running = false;
        }

        void BuildCanopy(Transform player)
        {
            var go = new GameObject("Canopy");
            go.transform.SetParent(player, false);
            go.transform.localPosition = new Vector3(0f, 3.2f, 0f);
            var m = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            m.name = "CanopyMesh";
            m.transform.SetParent(go.transform, false);
            m.transform.localScale = new Vector3(2.6f, 0.35f, 2.6f);
            var col = m.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var r = m.GetComponent<Renderer>();
            if (r != null) r.material.color = new Color(0.9f, 0.25f, 0.2f);
            _canopy = go.transform;
        }
    }
}
