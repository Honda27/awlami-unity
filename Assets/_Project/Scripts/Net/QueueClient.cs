// PATH: Assets/_Project/Scripts/Net/QueueClient.cs
// بيتحقق منه: زر «العب» بيبعت اللاعب للطابور، وزر تاني بيطلّعه.
using Mirror;
using Awlamy.Net;
using UnityEngine;

/// <summary>
/// عميل الطابور — بيتحط على بريفاب اللاعب. زر «العب» بينادي Join().
/// سطور التحقق: QUEUE_CLIENT_JOIN · QUEUE_CLIENT_LEFT · QUEUE_CLIENT_REJECT
/// </summary>
public class QueueClient : NetworkBehaviour
{
    public void Join()
    {
        if (!isLocalPlayer) { Debug.Log("QUEUE_CLIENT_REJECT reason=not_local"); return; }
        Debug.Log("QUEUE_CLIENT_JOIN");
        CmdJoin(NetBridge.NickName);
    }

    public void Leave()
    {
        if (!isLocalPlayer) return;
        Debug.Log("QUEUE_CLIENT_LEFT");
        CmdLeave();
    }

    [Command]
    private void CmdJoin(string playerName)
    {
        if (MatchQueue.Instance == null) { Debug.Log("QUEUE_CLIENT_REJECT reason=no_queue"); return; }
        MatchQueue.Instance.ServerJoin(connectionToClient, playerName);
    }

    [Command]
    private void CmdLeave()
    {
        if (MatchQueue.Instance == null) return;
        MatchQueue.Instance.ServerLeave(connectionToClient);
    }

    public override void OnStopClient()
    {
        if (MatchQueue.Instance != null && NetworkServer.active)
            MatchQueue.Instance.ServerLeave(connectionToClient);
    }
}
