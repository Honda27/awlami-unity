// DamageInfo.cs — وصف الضربة الواحدة، بالحقول اللي المواصفة حددتها بالحرف.
// كل نظام الضرر بيتكلم بالنيّة دي بدل رقم مجرّد: مين، بأي سلاح، فين، وهل في الراس.
using System;
using UnityEngine;

[Serializable]
public struct DamageInfo
{
    public float Amount;        // كام نقطة ضرر
    public string AttackerId;   // netId/معرّف الضارب (فاضي = البيئة/المنطقة)
    public string WeaponId;     // اسم السلاح
    public Vector3 Point;       // نقطة الإصابة
    public Vector3 Normal;      // اتجاه السطح المصاب
    public bool Headshot;       // ضربة راس

    public bool IsValid => Amount > 0f;

    public DamageInfo(float amount, string attackerId, string weaponId,
                      Vector3 point = default, Vector3 normal = default, bool headshot = false)
    {
        Amount = amount;
        AttackerId = attackerId ?? string.Empty;
        WeaponId = weaponId ?? string.Empty;
        Point = point;
        Normal = normal;
        Headshot = headshot;
    }

    public DamageInfo WithAmount(float amount)
    {
        var c = this;
        c.Amount = amount;
        return c;
    }

    public override string ToString()
        => $"DamageInfo({Amount} by {(string.IsNullOrEmpty(AttackerId) ? "world" : AttackerId)} via {WeaponId} head={Headshot})";
}
