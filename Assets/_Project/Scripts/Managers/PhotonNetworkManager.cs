// PhotonNetworkManager.cs — بقى واجهة قديمة بتعدّي كل حاجة على NetMatchManager.
// ليه سايبه موجود بدل ما أمسحه: أي مكوّن في السين أو أي كود بينادي
// PhotonNetworkManager.Instance بيفضل شغال من غير أي تعديل، وبنقلب التنفيذ تحته مرة واحدة.
// الاسم قديم — مفيش فوتون جوه الملف ده خلاص.
using UnityEngine;

public class PhotonNetworkManager : Singleton<PhotonNetworkManager>
{
    public int MapSeed => Awlamy.Net.NetMatchManager.Instance != null
        ? Awlamy.Net.NetMatchManager.Instance.MapSeed : 0;

    public bool IsConnected => Awlamy.Net.NetMatchManager.Instance != null && Awlamy.Net.NetMatchManager.Instance.IsConnected;
    public bool IsInRoom => Awlamy.Net.NetMatchManager.Instance != null && Awlamy.Net.NetMatchManager.Instance.IsInRoom;
    public int PlayerCount => Awlamy.Net.NetMatchManager.Instance != null ? Awlamy.Net.NetMatchManager.Instance.PlayerCount : 0;

    public string SelectedRegion
    {
        get => Awlamy.Net.Guard.Or(NetMatchManager.Instance, "NetMatchManager")?.SelectedRegion;
        set { if (Awlamy.Net.NetMatchManager.Instance != null) Awlamy.Net.NetMatchManager.Instance.SelectedRegion = value; }
    }

    public string CurrentRoomCode => Awlamy.Net.Guard.Or(NetMatchManager.Instance, "NetMatchManager")?.CurrentRoomCode;

    public void Connect() => Awlamy.Net.Guard.Or(NetMatchManager.Instance, "NetMatchManager")?.Connect();
    public void JoinOrCreateRoom() => Awlamy.Net.Guard.Or(NetMatchManager.Instance, "NetMatchManager")?.JoinOrCreateRoom();
    public void CreatePrivateRoom() => Awlamy.Net.Guard.Or(NetMatchManager.Instance, "NetMatchManager")?.CreatePrivateRoom();
    public void JoinRoomByCode(string code) => Awlamy.Net.Guard.Or(NetMatchManager.Instance, "NetMatchManager")?.JoinRoomByCode(code);
    public void LeaveRoom() => Awlamy.Net.Guard.Or(NetMatchManager.Instance, "NetMatchManager")?.LeaveRoom();
    public void OnArenaLoaded() => Awlamy.Net.Guard.Or(NetMatchManager.Instance, "NetMatchManager")?.OnArenaLoaded();
}
