using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Awlamy.BattleRoyale.Hud
{
    /// <summary>
    /// Thin Unity binding: reads DownedReviveController state, renders DownedHudModel.
    /// No logic lives here on purpose, so the screen stays testable.
    /// </summary>
    public sealed class DownedHud : MonoBehaviour
    {
        [SerializeField] Downed.DownedReviveController _controller;
        [SerializeField] GameObject _root;
        [SerializeField] Image _reviveBar;
        [SerializeField] TMP_Text _countdown;
        [SerializeField] TMP_Text _prompt;

        public bool TeammateInRange { get; set; }

        void OnEnable()
        {
            if (_controller != null) _controller.OnStateChanged += HandleState;
        }

        void OnDisable()
        {
            if (_controller != null) _controller.OnStateChanged -= HandleState;
        }

        void HandleState(Downed.DownedState state)
        {
            if (state == null) return;

            var snapshot = new HudSnapshot
            {
                IsDowned = state.IsDowned,
                IsDead = state.IsDead,
                Progress01 = state.Progress01,
                BleedOutRemaining = state.BleedOutRemaining,
                Health = state.Health,
                MaxHealth = state.MaxHealth,
                TeammateInRange = TeammateInRange,
            };

            Render(DownedHudModel.Build(snapshot));
        }

        public void Render(HudView view)
        {
            if (_root != null) _root.SetActive(view.Visible);
            if (_reviveBar != null) _reviveBar.fillAmount = view.BarFill;
            if (_countdown != null) _countdown.text = view.Countdown;
            if (_prompt != null) _prompt.text = PromptText(view.Prompt);
        }

        static string PromptText(DownedPrompt prompt)
        {
            switch (prompt)
            {
                case DownedPrompt.HoldToRevive: return "Hold E to revive";
                case DownedPrompt.Reviving: return "Reviving...";
                case DownedPrompt.WaitingForHelp: return "Downed - waiting for a teammate";
                case DownedPrompt.Dead: return "You died";
                default: return string.Empty;
            }
        }
    }
}
