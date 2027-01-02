// PATH: Assets/_Project/Scripts/Weapons/WeaponAttachment.cs
// تركيب المرفقات: سوكِت + تعديل إحصائية. السوكِتات موجودة في بريفابات السلاح الأربعة
// (Attach_Sight · Attach_Muzzle · Attach_Grip · Attach_Mag) والـ12 variant بيرثوهم.
//
// القاعدة: سوكِت مش موجود = سطر واضح و return false — ممنوع exception وممنوع سكوت.
// سطور القياس: ATTACH_MOUNT · ATTACH_SOCKET_MISS · ATTACH_APPLY · ATTACH_REMOVE
using System.Collections.Generic;
using UnityEngine;
using Mirror;

public enum AttachmentSlot { Sight = 0, Muzzle = 1, Grip = 2, Mag = 3 }

[System.Serializable]
public struct AttachmentSpec
{
    public AttachmentSlot Slot;
    public string Id;
    public float RecoilMul;     // ١ = مفيش تغيير
    public float SpreadMul;
    public int MagAdd;
    public float AimFovSet;     // ٠ = مفيش تغيير
    public GameObject VisualPrefab;   // اختياري: موديل المرفق
}

public class WeaponAttachment : MonoBehaviour
{
    [SerializeField] private WeaponBase _weapon;

    private readonly Dictionary<AttachmentSlot, AttachmentSpec> _mounted = new Dictionary<AttachmentSlot, AttachmentSpec>();
    private readonly Dictionary<AttachmentSlot, GameObject> _visuals = new Dictionary<AttachmentSlot, GameObject>();
    private readonly Dictionary<AttachmentSlot, int> _magBase = new Dictionary<AttachmentSlot, int>();

    public static string SocketName(AttachmentSlot slot) => "Attach_" + slot;

    private void Awake()
    {
        if (_weapon == null) _weapon = GetComponent<WeaponBase>();
        if (_weapon == null) _weapon = GetComponentInParent<WeaponBase>();
    }

    public Transform FindSocket(AttachmentSlot slot)
    {
        var t = transform.Find(SocketName(slot));          // أولاد الجذر
        if (t != null) return t;
        foreach (var c in GetComponentsInChildren<Transform>(true))
            if (c.name == SocketName(slot)) return c;
        return null;
    }

    /// <summary>يركّب مرفق. بيرجع false بسبب مكتوب لو السوكِت مش موجود أو السلاح مش متحل.</summary>
    public bool Mount(AttachmentSpec spec)
    {
        if (_weapon == null)
        {
            Debug.LogWarning($"ATTACH_SOCKET_MISS slot={spec.Slot} id={spec.Id} reason=no_weapon object={name}");
            return false;
        }
        var socket = FindSocket(spec.Slot);
        if (socket == null)
        {
            Debug.LogWarning($"ATTACH_SOCKET_MISS slot={spec.Slot} id={spec.Id} expected={SocketName(spec.Slot)} object={name}");
            return false;
        }

        // ٢ يناير: المرفق كان بيتركّب من غير ما يتشال من الجرد — خصم على السيرفر.
        if (NetworkServer.active)
        {
            var inv = GetComponentInParent<Awlamy.Loot.PlayerInventory>();
            if (inv != null)
            {
                if (!string.IsNullOrEmpty(spec.Id) && inv.ServerCountOf(spec.Id) > 0)
                {
                    inv.ServerRemove(spec.Id, 1);
                    Debug.Log($"ATTACH_CONSUME id={spec.Id} slot={spec.Slot} object={name}");
                }
                else Debug.Log($"ATTACH_CONSUME_SKIP id={spec.Id} slot={spec.Slot} reason=not_in_inventory object={name}");
            }
            else Debug.Log($"ATTACH_CONSUME_SKIP id={spec.Id} slot={spec.Slot} reason=no_inventory object={name}");
        }

        Unmount(spec.Slot);
        _mounted[spec.Slot] = spec;

        if (spec.VisualPrefab != null)
        {
            var go = Instantiate(spec.VisualPrefab, socket, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            _visuals[spec.Slot] = go;
        }

        ApplyStats();
        Debug.Log($"ATTACH_MOUNT slot={spec.Slot} id={spec.Id} socket={SocketName(spec.Slot)} object={name}");
        return true;
    }

    public bool Unmount(AttachmentSlot slot)
    {
        if (!_mounted.ContainsKey(slot)) return false;
        _mounted.Remove(slot);
        if (_visuals.TryGetValue(slot, out var go))
        {
            if (go != null) Destroy(go);
            _visuals.Remove(slot);
        }
        ApplyStats();
        Debug.Log($"ATTACH_REMOVE slot={slot} object={name}");
        return true;
    }

    public string ToCsv()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var kv in _mounted)
        {
            if (sb.Length > 0) sb.Append(';');
            sb.Append((int)kv.Key).Append(':').Append(kv.Value.Id);
        }
        return sb.ToString();
    }

    private void ApplyStats()
    {
        float recoil = 1f, spread = 1f, aimFov = 0f;
        int magAdd = 0;
        foreach (var kv in _mounted)
        {
            recoil *= (kv.Value.RecoilMul > 0f ? kv.Value.RecoilMul : 1f);
            spread *= (kv.Value.SpreadMul > 0f ? kv.Value.SpreadMul : 1f);
            magAdd += kv.Value.MagAdd;
            if (kv.Value.AimFovSet > 0f) aimFov = kv.Value.AimFovSet;
        }

        _weapon.RecoilKick = _weapon.BaseRecoilKick * recoil;
        _weapon.Spread = _weapon.BaseSpread * spread;
        if (aimFov > 0f) _weapon.AimFov = aimFov;
        _weapon.MagSize = Mathf.Max(1, _weapon.BaseMagSize + magAdd);

        Debug.Log($"ATTACH_APPLY object={name} recoil={_weapon.RecoilKick:F3} spread={_weapon.Spread:F2} mag={_weapon.MagSize} n={_mounted.Count}");
    }
}
