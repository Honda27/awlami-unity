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
        get => Guard.Or(Awlamy.Net.NetMatchManager.Instance, "NetMatchManager")?.SelectedRegion;
        set { if (Awlamy.Net.NetMatchManager.Instance != null) Awlamy.Net.NetMatchManager.Instance.SelectedRegion = value; }
    }

    public string CurrentRoomCode => Guard.Or(Awlamy.Net.NetMatchManager.Instance, "NetMatchManager")?.CurrentRoomCode;

    public void Connect() => Guard.Or(Awlamy.Net.NetMatchManager.Instance, "NetMatchManager")?.Connect();
    public void JoinOrCreateRoom() => Guard.Or(Awlamy.Net.NetMatchManager.Instance, "NetMatchManager")?.JoinOrCreateRoom();
    public void CreatePrivateRoom() => Guard.Or(Awlamy.Net.NetMatchManager.Instance, "NetMatchManager")?.CreatePrivateRoom();
    public void JoinRoomByCode(string code) => Guard.Or(Awlamy.Net.NetMatchManager.Instance, "NetMatchManager")?.JoinRoomByCode(code);
    public void LeaveRoom() => Guard.Or(Awlamy.Net.NetMatchManager.Instance, "NetMatchManager")?.LeaveRoom();
    public void OnArenaLoaded() => Guard.Or(Awlamy.Net.NetMatchManager.Instance, "NetMatchManager")?.OnArenaLoaded();
}
