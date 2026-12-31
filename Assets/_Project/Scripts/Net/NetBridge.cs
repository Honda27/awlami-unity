// NetBridge.cs — السطح الوحيد اللي كود اللعبة بيتكلم بيه مع الشبكة، مبني على Mirror.
// سبب وجوده: ١٥ ملف كانوا بينادوا PhotonNetwork مباشرة، وكل واحد بطريقة. بدل ما كل
// ملف يتصل بـMirror بطريقته، كلهم بيتكلموا مع ده — والتحويل بيبقى سطر واحد لكل نداء.
// اللي مش ليه مقابل مباشر في Mirror (اسم اللاعب، قايمة اللاعبين) بيتخزن هنا
// وطبقة الشبكة هي اللي بتملاه من NetworkServer/NetworkClient.
using System.Collections.Generic;
using Mirror;
using UnityEngine;

namespace Awlamy.Net
{
public struct NetPlayer
{
    public string userId;
    public string nickName;
}

public static class NetBridge
{
    public static string NickName { get; set; } = "Player";

    public static bool IsServer => NetworkServer.active;
    public static bool IsClient => NetworkClient.active;

    public static string LocalUserId =>
        NetworkClient.localPlayer != null ? NetworkClient.localPlayer.netId.ToString() : "";

    public static string LocalNickName => NickName;

    // بتتملا من طبقة الشبكة (MirrorMatchManager) — مش بتتقرا من Photon ولا من أي مكان تاني
    public static readonly List<NetPlayer> Players = new List<NetPlayer>();

    public static void ClearPlayers() => Players.Clear();

    public static void AddPlayer(string id, string nick) =>
        Players.Add(new NetPlayer { userId = id, nickName = nick });

    public static bool IsMasterClient => NetworkServer.active;
}
}
