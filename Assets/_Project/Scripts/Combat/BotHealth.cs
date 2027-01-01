// BotHealth.cs — جسر IDamageable للبوتس. BotStateMachine عنده TakeDamage خاص بيه،
// والملف ده بيخلّي مسار الضرر الجديد (HitboxRouter → IDamageable) يوصله من غير ما نلمس البوت.
using UnityEngine;

public class BotHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private int _maxHealth = 100;
    private BotStateMachine _bot;
    private int _health;

    public int MaxHealth => _maxHealth;
    public int Health => _health;
    public bool IsAlive => _health > 0;

    private void Awake()
    {
        _bot = GetComponent<BotStateMachine>();
        _health = _maxHealth;
    }

    public void ApplyDamage(in DamageInfo info)
    {
        if (!IsAlive || !info.IsValid) return;

        _health = Mathf.Max(0, _health - Mathf.RoundToInt(info.Amount));
        Debug.Log($"[BotHealth] {name} -{info.Amount} → {_health}/{_maxHealth} by={(string.IsNullOrEmpty(info.AttackerId) ? "world" : info.AttackerId)}");

        Transform attacker = null;
        if (!string.IsNullOrEmpty(info.AttackerId))
        {
            foreach (var nb in FindObjectsOfType<PlayerStateMachine>())
                if (nb.netId.ToString() == info.AttackerId) { attacker = nb.transform; break; }
        }

        _bot?.TakeDamage(Mathf.RoundToInt(info.Amount), attacker);
    }
}
