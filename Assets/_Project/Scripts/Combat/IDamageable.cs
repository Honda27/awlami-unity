// IDamageable.cs — العقد الوحيد اللي أي حاجة بتاخد ضرر لازم تنفّذه.
// كان ناقص خالص: الرصاصة كانت بتضرب وتقف.
public interface IDamageable
{
    void ApplyDamage(in DamageInfo info);
    bool IsAlive { get; }
}
