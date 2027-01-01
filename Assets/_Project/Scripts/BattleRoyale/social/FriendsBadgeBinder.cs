// FriendsBadgeBinder.cs — بيربط نظام الأصدقاء بشارة الشريط السفلي.
// ملف جديد. بيتحط على نفس GameObject اللي عليه FriendsService.
//
// كل ما يحصل تغيير (دعوة جديدة · قبول · رفض · انتهاء) الشارة بتتحدث.
// وكمان بيفحص كل ثانية عشان الدعوات اللي بتنتهي بالوقت.
//
// سطور التحقق: FRIENDS_BADGE count=…

using UnityEngine;
using Awlamy.BattleRoyale.Lobby;

namespace Awlamy.BattleRoyale.Social
{
    public sealed class FriendsBadgeBinder : MonoBehaviour
    {
        [SerializeField] LobbyBottomBar _bar;
        [SerializeField] float _pollSeconds = 1f;

        float _nextPoll;
        int _lastCount = -1;

        void Awake()
        {
            if (_bar == null) _bar = FindObjectOfType<LobbyBottomBar>(true);
        }

        void OnEnable()
        {
            if (FriendsService.Instance != null)
                FriendsService.Instance.OnChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            if (FriendsService.Instance != null)
                FriendsService.Instance.OnChanged -= Refresh;
        }

        void Update()
        {
            if (Time.unscaledTime < _nextPoll) return;
            _nextPoll = Time.unscaledTime + _pollSeconds;
            Refresh();
        }

        void Refresh()
        {
            var svc = FriendsService.Instance;
            if (svc == null || _bar == null) return;

            int count = svc.PendingInviteCount(svc.LocalPlayerId());
            if (count == _lastCount) return;
            _lastCount = count;
            _bar.SetBadge(count);
            Debug.Log($"FRIENDS_BADGE count={count}");
        }
    }
}
