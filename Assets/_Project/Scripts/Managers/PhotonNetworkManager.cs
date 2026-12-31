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
        get => Awlamy.Net.NetMatchManager.Instance?.SelectedRegion;
        set { if (Awlamy.Net.NetMatchManager.Instance != null) Awlamy.Net.NetMatchManager.Instance.SelectedRegion = value; }
    }

    public string CurrentRoomCode => Awlamy.Net.NetMatchManager.Instance?.CurrentRoomCode;

    public void Connect() => Awlamy.Net.NetMatchManager.Instance?.Connect();
    public void JoinOrCreateRoom() => Awlamy.Net.NetMatchManager.Instance?.JoinOrCreateRoom();
    public void CreatePrivateRoom() => Awlamy.Net.NetMatchManager.Instance?.CreatePrivateRoom();
    public void JoinRoomByCode(string code) => Awlamy.Net.NetMatchManager.Instance?.JoinRoomByCode(code);
    public void LeaveRoom() => Awlamy.Net.NetMatchManager.Instance?.LeaveRoom();
    public void OnArenaLoaded() => Awlamy.Net.NetMatchManager.Instance?.OnArenaLoaded();
}
