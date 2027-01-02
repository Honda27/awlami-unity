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

    [SyncVar(hook = nameof(HookArmorChanged))] private int _armor;
    [SyncVar] private int _armorLevel;
    [SyncVar] private int _helmetLevel;

    public int Armor => _armor;
    public int MaxArmor => _maxArmor;
    public int ArmorLevel => _armorLevel;
    public int HelmetLevel => _helmetLevel;
    public bool HasHelmet => _helmetLevel > 0;
    public float Normalized => _maxArmor <= 0 ? 0f : Mathf.Clamp01((float)_armor / _maxArmor);

    public event System.Action<int, int> OnArmorUpdated;

    void HookArmorChanged(int oldV, int newV) => OnArmorUpdated?.Invoke(newV, _maxArmor);

    public override void OnStartServer()
    {
        _armor = 0;
        Debug.Log($"ARMOR_READY netId={netId} armor={_armor}/{_maxArmor} lvl={_armorLevel} helmet={_helmetLevel}");
    }

    /// <summary>
    /// مدخل اللبس من اللوت (٢ يناير). ServerEquip كان صفر مستدعي، والالتقاط كان بيمسك
    /// موديل تاني (البلاك) — الدالة دي بتوحّد الاتنين: مستوى + خزان + بلاك.
    /// level = 0 معناها «مستوى من العنصر مش معروف» → بيتحط ٢ ويتكتب في اللوج.
    /// </summary>
    [Server]
    public void ServerEquipFromLoot(bool helmet, int level = 0)
    {
        int lvl = level <= 0 ? 2 : Mathf.Clamp(level, 1, MaxLevel);
        if (level <= 0) Debug.Log($"ARMOR_EQUIP_LEVEL_DEFAULT helmet={(helmet ? 1 : 0)} lvl={lvl} netId={netId}");

        if (helmet)
        {
            _helmetLevel = Mathf.Max(_helmetLevel, lvl);
        }
        else
        {
            _armorLevel = Mathf.Max(_armorLevel, lvl);
            _armor = _maxArmor;
            _plates = MaxPlates;
        }
        Debug.Log($"ARMOR_EQUIP netId={netId} helmet={(helmet ? 1 : 0)} lvl={lvl} armor={_armor}/{_maxArmor} plates={_plates} helmetLvl={_helmetLevel}");
    }

    [Server]
    public void ServerEquip(int armorAmount, int armorLevel, int helmetLevel)
    {
        if (armorLevel > 0) ServerEquipFromLoot(false, armorLevel);
        if (helmetLevel > 0) ServerEquipFromLoot(true, helmetLevel);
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
            // ٢ يناير: مفيش ×٢ هنا — التضاعف بيحصل مرة واحدة في HitboxRouter.Scale.
            // لو ضاعفناه هنا كمان يبقى الراس ×٤. اللي هنا: الخوذة بس.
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
        if (amount <= 0) return;
        _armor = Mathf.Clamp(_armor + amount, 0, _maxArmor);
        Debug.Log($"ARMOR_ADD netId={netId} amount={amount} now={_armor}/{_maxArmor}");
    }


    // ── بلاطات الدرع: إضافة على النظام الموجود، مش بديل ────────────────
    // (الملف الجاي من مدير اللعبة كان بيعرّف ArmorSystem تاني — ده كان هيكسر
    //  الترجمة بـCS0101، فالدوال والثوابت اندمجت هنا بدل ملف منفصل.)
    public const int MaxPlates = 3;
    public const float PlateValue = 50f;

    [SyncVar(hook = nameof(OnPlatesChanged))]
    [SerializeField] private int _plates;

    public static event System.Action<int, int> OnArmorChanged;

    public int Plates => _plates;
    public float ArmorPoints => _plates * PlateValue;
    public float MaxArmorPoints => MaxPlates * PlateValue;

    /// <summary>بيرجّع الضرر الفاضل بعد ما البلاطات تمتص.</summary>
    [Server]
    public float AbsorbServer(float incoming)
    {
        if (incoming <= 0f || _plates <= 0) return incoming;

        float armorLeft = _plates * PlateValue;
        float absorbed = Mathf.Min(armorLeft, incoming);
        float remaining = incoming - absorbed;
        float newArmor = armorLeft - absorbed;

        int newPlates = Mathf.CeilToInt(newArmor / PlateValue);
        if (newPlates != _plates)
        {
            Debug.Log($"ARMOR_BREAK netId={netId} from={_plates} to={newPlates}");
            _plates = newPlates;
        }

        Debug.Log($"ARMOR_ABSORB netId={netId} incoming={incoming:F1} absorbed={absorbed:F1} remaining={remaining:F1} plates={_plates}");
        return remaining;
    }

    [Server]
    public void AddPlate()
    {
        if (_plates >= MaxPlates) return;
        _plates++;
        Debug.Log($"ARMOR_PLATE_ADD netId={netId} plates={_plates}");
    }

    [Command]
    public void CmdAddPlate()
    {
        AddPlate();
    }

    private void OnPlatesChanged(int oldValue, int newValue)
    {
        OnArmorChanged?.Invoke(newValue, MaxPlates);
        Debug.Log($"ARMOR_SYNC netId={netId} plates={newValue}");
    }

    public string Summary() =>
        $"armor={_armor}/{_maxArmor} lvl={_armorLevel} helmet={_helmetLevel}";
}
