using UnityEngine;
using Awlamy.Net;
public class BotDeadState : IState
{
    private readonly BotStateMachine _sm;

    public BotDeadState(BotStateMachine sm)
    {
        _sm = sm;
    }

    public void Enter()
    {
        string killerId = _sm._lastKillerUserId; // empty if zone killed
        Guard.Or(NetRpcRelay.Instance, "NetRpcRelay")?.BotDied(_sm.netId, killerId);
    }

    public void Tick(float dt) { }
    public void Exit() { }
}