using System;

namespace Awlamy.BattleRoyale.Lobby
{
    public enum LobbyState { Idle, Hosting, Joining, Connected, MatchStarting, Failed }

    /// <summary>
    /// Pure lobby state machine: what the player can press and what the screen says.
    /// Keeps the UI script dumb so the flow can be tested without Unity.
    /// </summary>
    public sealed class LobbyFlow
    {
        public LobbyState State { get; private set; } = LobbyState.Idle;
        public string Message { get; private set; } = "Press HOST or JOIN";
        public bool CanHost => State == LobbyState.Idle || State == LobbyState.Failed;
        public bool CanJoin => State == LobbyState.Idle || State == LobbyState.Failed;
        public bool CanStartMatch => State == LobbyState.Connected;

        public event Action<LobbyState> OnStateChanged;

        public bool Host()
        {
            if (!CanHost) return false;
            Set(LobbyState.Hosting, "Starting host...");
            return true;
        }

        public bool Join(string address)
        {
            if (!CanJoin) return false;
            if (string.IsNullOrWhiteSpace(address)) { Set(LobbyState.Failed, "Enter an address first"); return false; }
            Set(LobbyState.Joining, $"Connecting to {address}...");
            return true;
        }

        public void OnConnected(int players)
        {
            if (State != LobbyState.Hosting && State != LobbyState.Joining) return;
            Set(LobbyState.Connected, $"Connected - {players} player(s)");
        }

        public void OnPlayerCountChanged(int players)
        {
            if (State == LobbyState.Connected)
                Message = $"Connected - {players} player(s)";
        }

        public bool StartMatch()
        {
            if (!CanStartMatch) return false;
            Set(LobbyState.MatchStarting, "Starting match...");
            return true;
        }

        public void OnDisconnected(string reason)
        {
            Set(LobbyState.Failed, string.IsNullOrEmpty(reason) ? "Disconnected" : reason);
        }

        public void BackToIdle() => Set(LobbyState.Idle, "Press HOST or JOIN");

        void Set(LobbyState next, string message)
        {
            State = next;
            Message = message;
            OnStateChanged?.Invoke(next);
        }
    }
}
