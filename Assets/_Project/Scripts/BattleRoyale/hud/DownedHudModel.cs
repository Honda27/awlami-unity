using System;

namespace Awlamy.BattleRoyale.Hud
{
    public enum DownedPrompt { None, HoldToRevive, Reviving, WaitingForHelp, Dead }

    public struct HudSnapshot
    {
        public bool IsDowned;
        public bool IsDead;
        public float Progress01;
        public float BleedOutRemaining;
        public float Health;
        public float MaxHealth;
        public bool TeammateInRange;
    }

    public struct HudView
    {
        public bool Visible;
        public float BarFill;
        public string Countdown;
        public DownedPrompt Prompt;
        public float HealthFraction;
    }

    /// <summary>
    /// Pure view model for the downed HUD: decides what the player sees each frame.
    /// Keeping it out of the MonoBehaviour means the screen can be tested without Unity.
    /// </summary>
    public static class DownedHudModel
    {
        public static HudView Build(in HudSnapshot s)
        {
            var view = new HudView
            {
                HealthFraction = s.MaxHealth <= 0f ? 0f : Clamp01(s.Health / s.MaxHealth),
                Visible = s.IsDowned || s.IsDead,
            };

            if (s.IsDead)
            {
                view.Prompt = DownedPrompt.Dead;
                view.BarFill = 0f;
                view.Countdown = "0:00";
                return view;
            }

            if (!s.IsDowned)
            {
                view.Prompt = DownedPrompt.None;
                return view;
            }

            view.BarFill = Clamp01(s.Progress01);
            view.Countdown = FormatSeconds(s.BleedOutRemaining);

            if (s.Progress01 > 0f)
                view.Prompt = DownedPrompt.Reviving;
            else if (s.TeammateInRange)
                view.Prompt = DownedPrompt.HoldToRevive;
            else
                view.Prompt = DownedPrompt.WaitingForHelp;

            return view;
        }

        public static string FormatSeconds(float seconds)
        {
            if (seconds < 0f) seconds = 0f;
            int total = (int)Math.Ceiling(seconds);
            return (total / 60) + ":" + (total % 60).ToString("00");
        }

        static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
