// PATH: Assets/_Project/Scripts/Weapons/WeaponSwitcher.cs
// بيتحقق منه: اللاعب بيبدّل بين الأسلحة اللي شايلها، والتبديل بيتم على السيرفر وبيتزامن مع الكل.
using Mirror;
using UnityEngine;
using UnityEngine.InputSystem;
using Awlamy.Core;

/// <summary>
/// تبديل السلاح — بيتحط على بريفاب اللاعب. بيلقط كل WeaponBase تحت اللاعب
/// وبيشغّل واحدة بس، والتبديل بيتنفّذ على السيرفر (Cmd) وبيتزامن بـSyncVar.
/// سطور التحقق: WEAPON_SWITCH · WEAPON_SLOT_SYNC · WEAPON_SWITCH_REJECT
/// </summary>
public class WeaponSwitcher : NetworkBehaviour
{
    [SerializeField] private WeaponBase[] _weapons;
    [SerializeField] private bool _useNumberKeys = true;
    [SerializeField] private bool _useScroll = true;

    [SyncVar(hook = nameof(OnSlotChanged))] private int _slot;

    public int Slot => _slot;
    public int Count => _weapons != null ? _weapons.Length : 0;

    /// <summary>السلاح الشغال دلوقتي — اللي المفروض يضرب.</summary>
    public WeaponBase Active =>
        (_weapons != null && _slot >= 0 && _slot < _weapons.Length) ? _weapons[_slot] : null;

    /// <summary>القايمة لازم تتملى على السيرفر كمان — OnStartClient مش بيتنفذ على سيرفر مش مستضيف،
    /// فكانت القايمة فاضية والسلاح الشغال null (وبالتالي فحص الذخيرة ما بيشتغلش).</summary>
    public override void OnStartServer()
    {
        EnsureWeapons();
<<<<<<< HEAD
        Mark.Line($"WEAPON_SERVER_READY count={Count}");
=======
        Mark.I($"WEAPON_SERVER_READY count={Count}");
>>>>>>> feat/ui-rule-landscape
    }

    public override void OnStartClient()
    {
        EnsureWeapons();

        ApplyLocal(_slot);
        Debug.Log($"WEAPON_READY count={Count} slot={_slot}");
    }

    void EnsureWeapons()
    {
        if (_weapons == null || _weapons.Length == 0)
            _weapons = GetComponentsInChildren<WeaponBase>(true);
    }

    private void Update()
    {
        if (!isLocalPlayer || Count < 2) return;

        var kb = Keyboard.current;
        if (_useNumberKeys && kb != null)
        {
            if (kb[Key.Digit1].wasPressedThisFrame) Request(0);
            else if (kb[Key.Digit2].wasPressedThisFrame) Request(1);
            else if (kb[Key.Digit3].wasPressedThisFrame) Request(2);
        }

        if (_useScroll)
        {
            var mouse = Mouse.current;
            if (mouse != null)
            {
                float y = mouse.scroll.ReadValue().y;
                if (y > 0.1f) Request(Next());
                else if (y < -0.1f) Request(Prev());
            }
        }
    }

    private int Next() => (_slot + 1) % Count;
    private int Prev() => (_slot - 1 + Count) % Count;

    /// <summary>بيتنادى من زر في الواجهة كمان.</summary>
    public void Request(int index)
    {
        if (!isLocalPlayer) return;
        if (Count == 0) { Debug.Log("WEAPON_SWITCH_REJECT reason=no_weapons"); return; }
        if (index < 0 || index >= Count) { Debug.Log($"WEAPON_SWITCH_REJECT reason=index index={index} count={Count}"); return; }
        if (index == _slot) return;
        CmdSwitch(index);
    }

    [Command]
    private void CmdSwitch(int index)
    {
        if (_weapons == null || index < 0 || index >= _weapons.Length)
        {
            Debug.Log($"WEAPON_SWITCH_REJECT reason=server_index netId={netId} index={index}");
            return;
        }
        _slot = index;
        Debug.Log($"WEAPON_SWITCH netId={netId} slot={index} weapon={_weapons[index].GetType().Name}");
    }

    private void OnSlotChanged(int oldSlot, int newSlot)
    {
        ApplyLocal(newSlot);
        Debug.Log($"WEAPON_SLOT_SYNC netId={netId} slot={newSlot}");
    }

    private void ApplyLocal(int slot)
    {
        if (_weapons == null) return;
        for (int i = 0; i < _weapons.Length; i++)
        {
            if (_weapons[i] == null) continue;
            _weapons[i].gameObject.SetActive(i == slot);
        }
    }
}
