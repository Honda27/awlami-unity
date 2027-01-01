// ArmorSystem.cs — الدرع والخوذة. تحويل مباشر لـ character.gd ٥٢٦–٥٧٥ (take_damage).
//
// الأرقام المتفق عليها في الخريطة:
//   · خزان درع + مستوى درع + مستوى خوذة
//   · الضربة في الراس ×٢
//   · الخوذة بتمتص جزء من ضرر الراس
// نسب الامتصاص لكل مستوى هي اختيار هندسي (٣٠٪ / ٥٠٪ / ٧٠٪) — مكتوبة هنا كي تتغيّر من مكان واحد.
//
// سيرفر-سلطة: الحساب كله على السيرفر، والعرض بـSyncVar.

using Mirror;
using UnityEngine;

public sealed class ArmorSystem : NetworkBehaviour
{
    public const int MaxLevel = 3;
    static readonly float[] AbsorbByLevel = { 0f, 0.30f, 0.50f, 0.70f };  // 0..3

    [Header("الخزان")]
    [SerializeField] private int _maxArmor = 100;

    [SyncVar(hook = nameof(OnArmorChanged))] private int _armor;
    [SyncVar] private int _armorLevel;
    [SyncVar] private int _helmetLevel;

    public int Armor => _armor;
    public int MaxArmor => _maxArmor;
    public int ArmorLevel => _armorLevel;
    public int HelmetLevel => _helmetLevel;
    public bool HasHelmet => _helmetLevel > 0;
    public float Normalized => _maxArmor <= 0 ? 0f : Mathf.Clamp01((float)_armor / _maxArmor);

    public event System.Action<int, int> OnArmorUpdated;

    void OnArmorChanged(int oldV, int newV) => OnArmorUpdated?.Invoke(newV, _maxArmor);

    public override void OnStartServer()
    {
        _armor = 0;
        Debug.Log($"ARMOR_READY netId={netId} armor={_armor}/{_maxArmor} lvl={_armorLevel} helmet={_helmetLevel}");
    }

    [Server]
    public void ServerEquip(int armorAmount, int armorLevel, int helmetLevel)
    {
        _armor = Mathf.Clamp(armorAmount, 0, _maxArmor);
        _armorLevel = Mathf.Clamp(armorLevel, 0, MaxLevel);
        _helmetLevel = Mathf.Clamp(helmetLevel, 0, MaxLevel);
        Debug.Log($"ARMOR_EQUIP netId={netId} armor={_armor} lvl={_armorLevel} helmet={_helmetLevel}");
    }

    /// <summary>بيرجّع الضرر اللي بيوصل للصحة بعد الدرع والخوذة.</summary>
    [Server]
    public int ServerAbsorb(int incoming, bool headshot)
    {
        if (incoming <= 0) return 0;
        float dmg = incoming;

        if (headshot)
        {
            dmg *= 2f;                                        // الراس ×٢
            if (_helmetLevel > 0)
            {
                float absorb = AbsorbByLevel[Mathf.Clamp(_helmetLevel, 0, MaxLevel)];
                float blocked = dmg * absorb;
                dmg -= blocked;
                Debug.Log($"ARMOR_HELMET netId={netId} blocked={blocked:F1} lvl={_helmetLevel}");
            }
        }

        if (_armor > 0 && _armorLevel > 0)
        {
            float absorb = AbsorbByLevel[Mathf.Clamp(_armorLevel, 0, MaxLevel)];
            float want = dmg * absorb;
            int take = Mathf.Min(_armor, Mathf.RoundToInt(want));
            _armor -= take;
            dmg -= take;
            Debug.Log($"ARMOR_ABSORB netId={netId} took={take} left={_armor} dmg={dmg:F1}");
        }

        return Mathf.Max(0, Mathf.RoundToInt(dmg));
    }

    [Server]
    public void ServerAddArmor(int amount)
    {
        _armor = Mathf.Clamp(_armor + amount, 0, _maxArmor);
    }

    public string Summary() =>
        $"armor={_armor}/{_maxArmor} lvl={_armorLevel} helmet={_helmetLevel}";
}
