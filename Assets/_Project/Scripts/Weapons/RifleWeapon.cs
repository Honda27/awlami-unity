using BigRookGames.Weapons;
using Awlamy.Net;
using UnityEngine;

public class RifleWeapon : WeaponBase
{
    [SerializeField] private GameObject _hitEffectPrefab;
    [SerializeField] private GunfireController _gunVFX;

    [Header("Stats — القيم دي هي اللي كانت مكتوبة جوه Start() بالظبط")]
    [Tooltip("الضرر. الافتراضي 20 زي ما كان.")]
    [SerializeField] private int _damage = 20;
    [Tooltip("طلقات في الثانية. الافتراضي 8 زي ما كان.")]
    [SerializeField] private float _fireRate = 8f;
    [SerializeField] private int _magSize = 30;
    [SerializeField] private float _reloadTime = 2f;
    [SerializeField] private float _range = 150f;

    protected override void Start()
    {
        Damage = _damage;
        FireRate = _fireRate;
        MagSize = _magSize;
        ReloadTime = _reloadTime;
        Range = _range;
        base.Start();
    }

    protected override void Shoot()
    {
        // trigger muzzle flash + sound
        _gunVFX?.FireWeapon();

        // ١-١: الطلقة بقت سيرفر-سلطة — لو فيه NetworkWeaponFire، الضرر بيتحسب على السيرفر
        // والسطر اللي بعده (Raycast محلي) مابيتنفذش، فمفيش ضرر على العميل.
        if (TryNetworkFire(Camera.main.transform.position, Camera.main.transform.forward)) return;

        Transform cam = Camera.main.transform;
        Ray ray = new Ray(cam.position, cam.forward);
        int layerMask = LayerMask.GetMask("Player", "Bot", "Default"); // all layers it should hit

        Debug.DrawRay(_firePoint.position, cam.forward * Range, Color.yellow, 0.3f);
        EventBus.WeaponFired("Rifle");


        if (!Physics.Raycast(ray, out RaycastHit hit, Range, layerMask)) return;

        Debug.Log($"[Rifle] Hit: {hit.collider.gameObject.name}");

        if (hit.collider.transform.IsChildOf(transform.root)) return;

        if (_hitEffectPrefab != null)
            Instantiate(_hitEffectPrefab, hit.point, Quaternion.LookRotation(hit.normal));

        var botSM = hit.collider.GetComponentInParent<BotStateMachine>();
        if (botSM != null)
        {
            botSM.TakeDamage(Damage, transform.root);
            return;
        }

        var playerSM = hit.collider.GetComponentInParent<PlayerStateMachine>();
        if (playerSM != null)
            playerSM.RequestDamage(Damage, NetBridge.LocalUserId);
    }
}