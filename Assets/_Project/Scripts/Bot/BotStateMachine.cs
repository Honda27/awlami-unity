using System.Collections.Generic;
using UnityEngine;
using Mirror;
using Awlamy.Net;

public class BotStateMachine : NetworkBehaviour
{
    public BotPatrolState PatrolState { get; private set; }
    public BotAlertState AlertState { get; private set; }
    public BotShootState ShootState { get; private set; }
    public BotDeadState DeadState { get; private set; }

    [Header("Movement")]
    public float PatrolSpeed = 2f;
    public float ChaseSpeed = 6f;

    [Header("LOD")]
    public bool IsActive = true;

    [Header("Detection")]
    public float DetectionRange = 40f;
    public float DetectionFOV = 120f;
    public float ShootRange = 20f;
    public float ProximityRange = 8f; // close range detection

    [Header("Combat")]
    public int Damage = 10;
    public float FireRate = 0.8f;

    public Transform CurrentTarget { get; set; }
    public UnityEngine.AI.NavMeshAgent Agent { get; private set; }
    public Animator BotAnimator { get; private set; }
    public int CurrentHP { get; set; } = 100;
    public int MaxHP = 100;
    public int SpeedHash { get; private set; }
    public int DeadHash { get; private set; }
    public int AimingHash { get; private set; }
    public int MotionSpeedHash { get; private set; }

    private Transform _spine;
    private Quaternion _originalSpineRotation;
    private IState _currentState;
    internal string _lastKillerUserId = "";

    void Awake()
    {
        Agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        BotAnimator = GetComponentInChildren<Animator>();

        SpeedHash = Animator.StringToHash("Speed");
        DeadHash = Animator.StringToHash("Dead");
        AimingHash = Animator.StringToHash("Aiming");
        MotionSpeedHash = Animator.StringToHash("MotionSpeed");

        _spine = BotAnimator?.GetBoneTransform(HumanBodyBones.Chest);
        if (_spine != null)
            _originalSpineRotation = _spine.localRotation;

        PatrolState = new BotPatrolState(this);
        AlertState = new BotAlertState(this);
        ShootState = new BotShootState(this);
        DeadState = new BotDeadState(this);


        // disable ragdoll on start
        foreach (var rb in GetComponentsInChildren<Rigidbody>())
            rb.isKinematic = true;
    }

    void Start()
    {
        TransitionTo(PatrolState);
    }

    void Update()
    {
        if (!isServer) return;
        if (!IsActive) return;

        _currentState?.Tick(Time.deltaTime);

        if (_currentState != ShootState && _currentState != DeadState)
            DetectPlayer();
    }

    void LateUpdate()
    {
        if (_spine == null) return;

        if (_currentState == ShootState && CurrentTarget != null)
        {
            Vector3 dir = (CurrentTarget.position - _spine.position).normalized;
            _spine.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0, 50, 0);
        }
        else
        {
            _spine.localRotation = _originalSpineRotation;
        }
    }

    // بتتنادى من NetRpcRelay على كل جهاز (كانت [PunRPC])
    public void ApplyBotDied(string killerUserId)
    {
        // ragdoll
        BotAnimator.enabled = false;
        Agent.enabled = false;
        foreach (var rb in GetComponentsInChildren<Rigidbody>())
            rb.isKinematic = false;

        Guard.Or(BotManager.Instance, "BotManager")?.DecrementBotsRemaining();

       
        if (!string.IsNullOrEmpty(killerUserId))
            Guard.Or(ScoreManager.Instance, "ScoreManager")?.PlayerKilledBot(killerUserId);

        
        if (!string.IsNullOrEmpty(killerUserId) && killerUserId == NetBridge.LocalUserId)
            EventBus.BotKilled(0);

        if (isServer)
        {
            Guard.Or(EliminationManager.Instance, "EliminationManager")?.ReportElimination(
                $"BOT_{gameObject.name}_{netId}", 
                MatchManager.Instance.PlayersAlive,
                killerUserId 
            );
            StartCoroutine(DestroyAfterDelay());
        }
    }

    private System.Collections.IEnumerator DestroyAfterDelay()
    {
        yield return new WaitForSeconds(2f);
        NetworkServer.Destroy(gameObject);
    }

    private void DetectPlayer()
    {
        var players = GameObject.FindGameObjectsWithTag("Player");

        foreach (var player in players)
        {
            float dist = Vector3.Distance(transform.position, player.transform.position);
            if (dist > DetectionRange) continue;

           
            if (dist < ProximityRange)
            {
                CurrentTarget = player.transform;
                if (_currentState == PatrolState)
                    TransitionTo(AlertState);
                return;
            }

            // FOV detection of players
            Vector3 dirToPlayer = (player.transform.position - transform.position).normalized;
            float angle = Vector3.Angle(transform.forward, dirToPlayer);

            if (angle <= DetectionFOV * 0.5f)
            {
                if (Physics.Raycast(transform.position + Vector3.up, dirToPlayer,
                                     out RaycastHit hit, DetectionRange))
                {
                    if (hit.collider.GetComponentInParent<PlayerStateMachine>() != null)
                    {
                        CurrentTarget = player.transform;
                        if (_currentState == PatrolState)
                            TransitionTo(AlertState);
                        return;
                    }
                }
            }
        }
        // only clear target if not already chasing
        if (_currentState == PatrolState)
            CurrentTarget = null;
    }

    public void TakeDamage(int damage, Transform attacker = null)
    {
        if (!isServer)
        {
            // العميل مش مالك البوت — الطلب بيمشي من الريلاي للسيرفر
            uint attId = 0;
            if (attacker != null)
            {
                var attIdentity = attacker.GetComponentInParent<NetworkIdentity>();
                if (attIdentity != null) attId = attIdentity.netId;
            }
            Guard.Or(NetRpcRelay.Instance, "NetRpcRelay")?.RequestBotDamage(netId, damage, attId);
            return;
        }

        ServerApplyDamage(damage, attacker);
    }

    // السيرفر بس
    public void ServerApplyDamage(int damage, Transform attacker = null)
    {
        if (isServer)
        {
            if (!IsActive) { IsActive = true; Agent.enabled = true; }
            if (_currentState == DeadState) return;
            CurrentHP -= damage;
            CurrentHP = Mathf.Max(0, CurrentHP);

            if (attacker != null)
            {
               
                var attackerId = attacker.GetComponentInParent<NetworkIdentity>();
                _lastKillerUserId = attackerId != null
                    ? attackerId.netId.ToString()
                    : NetBridge.LocalUserId; // fallback

                if (_currentState != ShootState)
                {
                    CurrentTarget = attacker;
                    TransitionTo(AlertState);
                }
            }
            

            if (CurrentHP <= 0)
                TransitionTo(DeadState);
        }
    }

    public void TransitionTo(IState newState)
    {
        _currentState?.Exit();
        _currentState = newState;
        _currentState?.Enter();
    }
}