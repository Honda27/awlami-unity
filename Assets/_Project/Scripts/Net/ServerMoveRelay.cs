// ServerMoveRelay.cs — حركة اللاعب على السيرفر.
// جودت: net.gd ١٢٨–١٣٦ — العميل بيبعت موقعه والمضيف بيقبله زي ما هو (مفيش تحقق).
// هنا: العميل بيبعت، والسيرفر بيرفض أي نقلة أسرع من الحد، وبعدها بينشر للملاحظين.
// مفيش NetworkTransform في المشروع (٠ ذكر) — الملف ده هو البديل.

using Mirror;
using UnityEngine;

public sealed class ServerMoveRelay : NetworkBehaviour
{
    [Header("الإيقاع")]
    [Tooltip("كام مرة في الثانية العميل بيبعت")]
    [SerializeField] private float _sendHz = 15f;

    [Header("التحقق")]
    [Tooltip("أقصى سرعة مسموحة (م/ث) — أي أسرع بيترفض")]
    [SerializeField] private float _maxSpeed = 12f;
    [Tooltip("هامش سماحية على المسافة")]
    [SerializeField] private float _tolerance = 0.6f;
    [Tooltip("أقصى قفزة عمودية مقبولة")]
    [SerializeField] private float _maxVertical = 4f;

    [Header("التمليس عند الملاحظين")]
    [SerializeField] private float _lerpSpeed = 12f;

    private float _timer;
    private Vector3 _targetPos;
    private float _targetYaw;
    private Vector3 _lastServerPos;
    private float _lastServerTime;
    private int _rejected;

    public int Rejected => _rejected;

    void Start()
    {
        _targetPos = transform.position;
        _targetYaw = transform.eulerAngles.y;
        _lastServerPos = transform.position;
        _lastServerTime = Time.time;
        if (isServer) Debug.Log($"MOVENET_READY netId={netId} hz={_sendHz} maxSpeed={_maxSpeed}");
    }

    void Update()
    {
        if (isLocalPlayer && isClient)
        {
            _timer += Time.deltaTime;
            if (_timer < 1f / Mathf.Max(1f, _sendHz)) return;
            _timer = 0f;
            CmdSendState(transform.position, transform.eulerAngles.y);
        }
        else if (!isServer && !isLocalPlayer)
        {
            transform.position = Vector3.Lerp(transform.position, _targetPos, Time.deltaTime * _lerpSpeed);
            var e = transform.eulerAngles;
            e.y = Mathf.LerpAngle(e.y, _targetYaw, Time.deltaTime * _lerpSpeed);
            transform.eulerAngles = e;
        }
    }

    [Command(channel = Channels.Unreliable)]
    void CmdSendState(Vector3 pos, float yaw)
    {
        float now = Time.time;
        float dt = Mathf.Max(0.02f, now - _lastServerTime);
        float moved = Vector3.Distance(new Vector3(pos.x, 0f, pos.z), new Vector3(_lastServerPos.x, 0f, _lastServerPos.z));
        float allowed = _maxSpeed * dt + _tolerance;

        if (moved > allowed)
        {
            _rejected++;
            Debug.Log($"MOVENET_REJECT netId={netId} moved={moved:F2} allowed={allowed:F2} n={_rejected}");
            // بنرجّع اللاعب لمكانه الصح بدل ما نقبل النقلة
            TargetCorrect(connectionToClient, _lastServerPos, transform.eulerAngles.y);
            return;
        }
        if (Mathf.Abs(pos.y - _lastServerPos.y) > _maxVertical)
        {
            _rejected++;
            TargetCorrect(connectionToClient, _lastServerPos, transform.eulerAngles.y);
            return;
        }

        _lastServerPos = pos;
        _lastServerTime = now;
        RpcApplyState(pos, yaw);
    }

    [TargetRpc]
    void TargetCorrect(NetworkConnectionToClient conn, Vector3 pos, float yaw)
    {
        transform.position = pos;
        var e = transform.eulerAngles; e.y = yaw; transform.eulerAngles = e;
        var cc = GetComponent<CharacterController>();
        if (cc != null) cc.enabled = true;
    }

    [ClientRpc(channel = Channels.Unreliable)]
    void RpcApplyState(Vector3 pos, float yaw)
    {
        if (isLocalPlayer) return;
        _targetPos = pos;
        _targetYaw = yaw;
    }
}
