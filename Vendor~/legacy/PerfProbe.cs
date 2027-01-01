// PerfProbe.cs — بيقيس الفريم والـdraw calls والـtris ويكتبهم في اللوج.
// «بقى أحلى» من غير رقم مرفوضة، وده اللي بيطلّع الرقم.
// ProfilerRecorder بيشتغل في Development Build (وبيعمل no-op في غيره).
using Unity.Profiling;
using UnityEngine;

namespace Awlamy.World
{
    public class PerfProbe : MonoBehaviour
    {
        public float intervalSeconds = 5f;
        public float warmupSeconds = 10f;

        private ProfilerRecorder _drawCalls, _tris, _batches;
        private float _accum, _warm;
        private int _frames;

        private void OnEnable()
        {
            _drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            _tris      = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            _batches   = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
        }

        private void OnDisable()
        {
            if (_drawCalls.Valid) _drawCalls.Dispose();
            if (_tris.Valid) _tris.Dispose();
            if (_batches.Valid) _batches.Dispose();
        }

        private void Start()
        {
            Application.targetFrameRate = 60;
            Debug.Log($"GATE_PERF start target_fps=60 quality={QualitySettings.GetQualityLevel()} " +
                      $"vSync={QualitySettings.vSyncCount} shadows={QualitySettings.shadowDistance}");
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _warm += dt; _accum += dt; _frames++;
            if (_accum < intervalSeconds) return;

            float fps = _frames / _accum;
            long dc = _drawCalls.Valid ? _drawCalls.LastValue : -1;
            long tr = _tris.Valid ? _tris.LastValue : -1;
            long ba = _batches.Valid ? _batches.LastValue : -1;

            if (_warm >= warmupSeconds)
                Debug.Log($"GATE_PERF fps={fps:F1} frame_ms={(_accum / _frames) * 1000f:F2} " +
                          $"draw_calls={dc} tris={tr} batches={ba} t={_warm:F0}");

            _frames = 0; _accum = 0f;
        }
    }
}
