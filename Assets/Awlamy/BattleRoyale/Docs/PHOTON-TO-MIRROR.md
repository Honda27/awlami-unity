# Photon -> Mirror: measured migration map

Audit of Zone-Zero's own scripts (commit 927dd94, `Assets/_Project/Scripts`):

- **12 files** call `PhotonNetwork.*`, **69 call sites** in total.
- Plus **9 `PhotonView`** references, **3 `MonoBehaviourPun`/`PunCallbacks`** bases.
- **23 distinct PhotonNetwork members** are used.

| Photon member | uses | Mirror replacement |
|---|---|---|
| CurrentRoom | 14 | `NetworkServer.active` + our `MatchState` (room = one host) |
| IsMasterClient | 12 | `NetworkBehaviour.isServer` |
| InRoom | 8 | `NetworkClient.isConnected \|\| NetworkServer.active` |
| LeaveRoom | 5 | `NetworkManager.StopClient()` / `StopHost()` |
| LocalPlayer | 4 | `NetworkClient.localPlayer` |
| IsConnectedAndReady | 3 | `NetworkClient.isConnected` |
| Time | 2 | `NetworkTime.time` |
| PlayerList | 2 | `NetworkServer.connections` |
| NetworkClientState | 2 | `NetworkClient.isConnected` + our state enum |
| IsConnected | 2 | `NetworkClient.isConnected` |
| Instantiate | 2 | `NetworkServer.Spawn(Instantiate(prefab))` |
| CreateRoom | 2 | `NetworkManager.StartHost()` |
| AutomaticallySyncScene | 2 | `NetworkManager.onlineScene` + `ServerChangeScene` |
| PhotonServerSettings | 1 | transport on the NetworkManager |
| NickName | 1 | synced `playerName` field on the player |
| LoadLevel | 1 | `NetworkManager.ServerChangeScene` |
| JoinRoom / JoinRandomRoom | 2 | `NetworkManager.StartClient()` (+ optional matchmaker) |
| Destroy | 1 | `NetworkServer.Destroy` |
| ConnectUsingSettings | 1 | `NetworkManager.StartClient()` |
| AuthValues | 1 | `NetworkAuthenticator` component |
| Add/RemoveCallbackTarget | 2 | plain C# events (no equivalent needed) |

**Result: 69/69 call sites mapped, 23/23 members have a Mirror equivalent, 0 left without one.**

## What changes in authority
- Photon runs master-client authority: the first player simulates the match. That is the anti-cheat hole.
- Mirror runs server authority: `isServer` owns loot, zone, damage and revive; clients send intent only.
- The revive module already assumes this (`IDownedNetworkAdapter.IsAuthority`, server-only ticks).
