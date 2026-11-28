using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// 호저: 움직이지 않는 터렛형 몬스터. 값은 GameBalanceConfig "몬스터 - 호저".
/// - 대기: idle 4장 반복(SimpleFrameAnimator의 walkFrames 칸에 idle을 넣고 IsMoving을 켜 둔다 - 호저는 걷지 않는다).
/// - 플레이어가 시야에 들어오면(몸 가운데에서 porcupineSightRange 안, 사이를 벽·장애물이 막지 않음 - MonsterBrain.IsSightBlocked)
///   가시를 세우고(raise-01~03, 마지막 장 유지 = 예고) 가시 준비 소리(AudioManager.PlayPorcupineRattle, 호저 자기 AudioSource)를 튼다.
/// - 발사: 소리 속에서 "탁" 하고 튀는 시각(porcupineShotTimes, 예고 시작부터)마다 그 순간 플레이어 방향으로 가시를 한 발씩 쏜다(PorcupineQuill).
///   발 수 = porcupineShotTimes 칸 수. 한 번(소리 한 번)에 쏜 가시는 한 묶음(PorcupineVolley)이라 몇 발이 맞아도 피해는 한 발만 들어간다.
///   발사 그림(shoot-01~03)은 발마다 가운데 장(shoot-02)이 발사 순간에 오도록 shoot-01을 한 장 먼저 시작하고, 발 사이에는 세운 자세(raise-03)로 돌아간다.
/// - 다음 예고는 앞 예고 시작에서 porcupineVolleyInterval 뒤다(= 첫 발부터 첫 발까지). 쏘는 동안 플레이어가 시야에서 사라지면 소리를 끊고 남은 발을 접는다.
/// - 일시정지(timeScale 0) 동안은 가시 준비 소리도 멈춰 두어, 다시 움직일 때 소리와 발사 시각이 어긋나지 않는다.
/// - 기절·마취(MonsterHealth)는 늑대와 같이 걸린다. 그동안은 예고·발사를 하지 않고, 하던 예고·발사는 소리와 함께 접는다.
/// - 피격·쓰러짐·시체·회수는 MonsterHealth·MonsterCorpsePickup이 늑대와 같이 한다. 시체 무게는 porcupineCorpseWeight(ICorpseWeight).
/// - 접촉 피해는 없다(MonsterBrain.UpdateCatch를 부르지 않는다). 추격음도 없다.
/// - 몸 그림은 가운데가 피벗보다 bodyCenterTexels만큼 앞(오른쪽)에 있어서, 좌우로 돌 때 그림자·다트 맞힘 원·가시 나가는 자리를 같이 옮긴다.
/// </summary>
[RequireComponent(typeof(NavMeshAgent), typeof(MonsterHealth))]
public class PorcupineMonsterAI : MonsterBrain, ICorpseWeight
{
    /// <summary>Idle = 대기, Windup = 예고(소리 시작 ~ 첫 발 전), Volley = 첫 발 뒤 남은 발을 쏘는 중.</summary>
    public enum Phase { Idle, Windup, Volley }

    [Header("그림 (PorcupineAssetBuilder가 채운다)")]
    [SerializeField] private Transform visual;
    [SerializeField] private Transform body;
    [SerializeField] private Transform shadow;
    [SerializeField] private Sprite[] raiseFrames;
    [SerializeField] private float raiseFrameRate = 7f;
    [SerializeField] private Sprite[] shootFrames;
    [SerializeField] private float shootFrameRate = 12f;
    [Tooltip("몸 그림 가운데의 피벗 기준 가로 위치(텍셀, 오른쪽을 볼 때). 왼쪽을 보면 반대로 옮긴다.")]
    [SerializeField] private float bodyCenterTexels = 1.5f;
    [Tooltip("몸 그림 1텍셀의 월드 크기(칸) = 1 / PPU x Visual 배율.")]
    [SerializeField] private float texelWorldSize = 1f / 16f;
    [Tooltip("가시가 나가는 높이 = 땅 위치(GamePosition) 기준(칸). 몸 가운데.")]
    [SerializeField] private float muzzleHeight = -0.34f;

    [Header("가시")]
    [SerializeField] private PorcupineQuill quillPrefab;

    [Header("기타")]
    [SerializeField] private string monsterTypeName = "호저";
    [SerializeField] private GameBalanceConfig config;
    [Tooltip("시야를 막는 충돌체의 레이어(늑대와 같다).")]
    [SerializeField] private LayerMask sightBlockingMask = ~0;

    private Phase phase = Phase.Idle;
    private float phaseTimer;
    private float readyTimer;
    private int nextShot;            // 이번 예고에서 다음에 쏠 발 번호(porcupineShotTimes 칸)
    private int shootAnimShot = -1;  // 발사 그림을 이미 시작한 발 번호
    private PorcupineVolley volley;
    private AudioSource rattleSource;
    private bool rattlePaused;
    private Vector2 aimDirection = Vector2.right;
    private float shadowBaseY;
    private Sprite[] heldRaiseFrame;

    private const float TimeEpsilon = 0.0001f;
    private static readonly float[] DefaultShotTimes = { 0.87f, 1.00f, 1.35f, 1.55f, 1.85f };

    public Phase CurrentPhase => phase;
    public MonsterHealth Health => health;
    /// <summary>쏜 횟수(소리 한 번 = 1. 첫 발을 쏠 때 센다).</summary>
    public int VolleysFired { get; private set; }
    /// <summary>지금까지 쏜 가시 수(발).</summary>
    public int ShotsFired { get; private set; }
    /// <summary>이번(마지막) 예고에서 쏜 가시 수.</summary>
    public int ShotsThisVolley { get; private set; }
    /// <summary>마지막 예고의 첫 발을 쏜 시각(Time.time). 아직 안 쐈으면 음수.</summary>
    public float LastFireTime { get; private set; } = -1f;
    /// <summary>마지막 가시 한 발을 쏜 시각(Time.time). 아직 안 쐈으면 음수.</summary>
    public float LastShotTime { get; private set; } = -1f;
    /// <summary>가시 준비 소리가 지금 재생 중인지(클립이 없거나 오디오가 꺼져 있으면 false).</summary>
    public bool RattlePlaying => rattleSource != null && rattleSource.isPlaying;
    /// <summary>이번 예고를 시작한 시각(Time.time).</summary>
    public float WindupStartTime { get; private set; } = -1f;
    public Vector2 AimDirection => aimDirection;
    public bool FacingLeft => visualRenderer != null && visualRenderer.flipX;
    /// <summary>가시가 나가는 자리(몸 가운데, 2D 좌표).</summary>
    public Vector2 MuzzlePosition => GamePosition + new Vector2(BodyCenterOffsetX, muzzleHeight);
    public int CorpseWeight => config != null ? config.porcupineCorpseWeight : 12;

    private float BodyCenterOffsetX => (FacingLeft ? -bodyCenterTexels : bodyCenterTexels) * texelWorldSize;
    private float SightRange => config != null ? config.porcupineSightRange : 8f;
    /// <summary>가시를 쏘는 시각(초, 예고 시작부터). GameBalanceConfig.porcupineShotTimes, 비어 있으면 기본값.</summary>
    public float[] ShotTimes => config != null && config.porcupineShotTimes != null && config.porcupineShotTimes.Length > 0 ? config.porcupineShotTimes : DefaultShotTimes;
    private float VolleyInterval => config != null ? config.porcupineVolleyInterval : 2.5f;
    private int QuillDamage => config != null ? config.porcupineQuillDamage : 20;
    private float QuillRange => config != null ? config.porcupineQuillRange : 8f;
    private float QuillSpeed => config != null ? config.porcupineQuillSpeed : 9f;

    protected override LayerMask SightBlockingMask => sightBlockingMask;
    protected override float CatchRange => 0f;
    protected override int CatchDamage => 0;
    protected override string MonsterTypeName => monsterTypeName;
    protected override Transform Visual => visual;
    protected override AudioClip ChaseClip => null;
    protected override bool IsChaseState => false;
    protected override bool IsSearchState => false;
    protected override GameBalanceConfig Config => config;
    protected override void EnterSearchState() { }
    protected override void OnSearchFinished() { }

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<MonsterHealth>();
        frameAnimator = body != null ? body.GetComponent<SimpleFrameAnimator>() : null;
        facingFlipper = body != null ? body.GetComponent<AnimalFacingFlipper>() : null;
        visualRenderer = body != null ? body.GetComponent<SpriteRenderer>() : null;
        agent.updateRotation = false;
        agent.updateUpAxis = false;
        agent.speed = 0f; // 제자리형: 길을 찾지 않고 움직이지 않는다
        if (shadow != null) shadowBaseY = shadow.localPosition.y;
        if (raiseFrames != null && raiseFrames.Length > 0) heldRaiseFrame = new[] { raiseFrames[raiseFrames.Length - 1] };
    }

    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) player = playerObj.transform;
        else Debug.LogWarning($"{name}: no GameObject tagged 'Player' found in the scene.");
        UpdateVisualPosition();
        ApplyFacingOffsets();
    }

    private void Update()
    {
        UpdateVisualPosition();
        SyncRattlePause();
        if (readyTimer > 0f) readyTimer -= Time.deltaTime;
        if (health == null || health.IsDead)
        {
            if (phase != Phase.Idle) StopVolley(); // 쓰러지면 소리와 남은 발을 접는다(그림은 쓰러짐 그대로)
            ApplyFacingOffsets();
            return;
        }
        if (frameAnimator != null) frameAnimator.IsMoving = true; // walkFrames 칸 = idle 4장

        if (health.IsIncapacitated || player == null)
        {
            if (phase != Phase.Idle) CancelWindup();
            ApplyFacingOffsets();
            return;
        }

        bool seen = CanSeePlayer();
        if (phase == Phase.Idle)
        {
            if (seen && readyTimer <= TimeEpsilon) BeginWindup();
        }
        else if (!seen)
        {
            CancelWindup();
        }
        else
        {
            UpdateVolley();
        }

        ApplyFacingOffsets();
    }

    // 예고·발사 중 한 프레임: 소리 속 시각(ShotTimes)이 지난 발을 쏜다. 발마다 발사 그림은 가운데 장(shoot-02)이 발사 순간에 오도록 한 장 먼저 시작한다.
    private void UpdateVolley()
    {
        Aim();
        phaseTimer += Time.deltaTime;
        float[] times = ShotTimes;
        float shootLead = shootFrames != null && shootFrames.Length > 1 ? 1f / Mathf.Max(shootFrameRate, 0.01f) : 0f;
        if (nextShot < times.Length && shootAnimShot < nextShot && phaseTimer >= times[nextShot] - shootLead - TimeEpsilon)
        {
            shootAnimShot = nextShot;
            frameAnimator?.PlayOnce(shootFrames, shootFrameRate);
        }
        else if (nextShot < times.Length && shootAnimShot < nextShot && frameAnimator != null &&
                 !frameAnimator.IsHolding && !frameAnimator.IsPlayingHurt && !frameAnimator.IsPlayingOnce)
        {
            frameAnimator.PlayAndHold(heldRaiseFrame, raiseFrameRate); // 발 사이, 또는 예고 중에 맞은 뒤 다시 세운 자세로
        }
        while (nextShot < times.Length && phaseTimer >= times[nextShot] - TimeEpsilon) FireShot(nextShot++);
        if (nextShot >= times.Length) FinishVolley();
    }

    private bool CanSeePlayer()
    {
        Vector2 eye = MuzzlePosition;
        Vector2 target = PlayerGamePosition;
        return Vector2.Distance(eye, target) <= SightRange && !IsSightBlocked(eye, target);
    }

    private void Aim()
    {
        Vector2 to = PlayerGamePosition - MuzzlePosition;
        if (to.sqrMagnitude > 0.0001f) aimDirection = to.normalized;
        facingFlipper?.SetMoveDirection(aimDirection);
    }

    private void BeginWindup()
    {
        phase = Phase.Windup;
        phaseTimer = 0f;
        nextShot = 0;
        shootAnimShot = -1;
        ShotsThisVolley = 0;
        volley = new PorcupineVolley(); // 이번 소리 한 번에 쏘는 가시 묶음 - 피해는 한 발만
        WindupStartTime = Time.time;
        Aim();
        frameAnimator?.PlayAndHold(raiseFrames, raiseFrameRate);
        if (rattleSource == null) rattleSource = gameObject.AddComponent<AudioSource>();
        rattlePaused = false;
        AudioManager.Instance?.PlayPorcupineRattle(rattleSource);
    }

    // 예고·발사를 접는다(시야에서 사라짐, 기절·마취). 이미 몇 발 쐈으면 다음 예고는 원래 간격(porcupineVolleyInterval)을 지킨다.
    private void CancelWindup()
    {
        if (phase == Phase.Volley) readyTimer = Mathf.Max(0f, VolleyInterval - phaseTimer);
        StopVolley();
        frameAnimator?.ReleaseHold();
    }

    private void StopVolley()
    {
        phase = Phase.Idle;
        phaseTimer = 0f;
        nextShot = 0;
        shootAnimShot = -1;
        volley = null;
        if (rattleSource != null) rattleSource.Stop();
        rattlePaused = false;
    }

    // 마지막 발을 쏜 프레임. 소리는 끝까지 둔다. 다음 예고는 이번 예고 시작에서 porcupineVolleyInterval 뒤.
    private void FinishVolley()
    {
        readyTimer = Mathf.Max(0f, VolleyInterval - phaseTimer);
        phase = Phase.Idle;
        phaseTimer = 0f;
        nextShot = 0;
        volley = null;
    }

    private void FireShot(int index)
    {
        Aim();
        if (index == 0)
        {
            phase = Phase.Volley;
            VolleysFired++;
            LastFireTime = Time.time;
        }
        ShotsFired++;
        ShotsThisVolley++;
        LastShotTime = Time.time;
        if (quillPrefab == null) return;

        Vector2 origin = MuzzlePosition;
        PorcupineQuill quill = Instantiate(quillPrefab, new Vector3(origin.x, origin.y, 0f), Quaternion.identity);
        quill.Launch(aimDirection, QuillSpeed, QuillRange, QuillDamage, monsterTypeName, volley);
    }

    // 일시정지(timeScale 0) 동안 가시 준비 소리를 멈춰 둔다 - 발사 시각은 게임 시간으로 세므로 소리도 같이 멈춰야 어긋나지 않는다.
    private void SyncRattlePause()
    {
        if (rattleSource == null) return;
        if (Time.timeScale <= 0f)
        {
            if (rattleSource.isPlaying) { rattleSource.Pause(); rattlePaused = true; }
        }
        else if (rattlePaused)
        {
            rattleSource.UnPause();
            rattlePaused = false;
        }
    }

    private void OnDisable()
    {
        if (rattleSource != null) rattleSource.Stop();
        rattlePaused = false;
    }

    // 몸 가운데가 바라보는 쪽으로 치우쳐 있으므로, 그림자와 다트 맞힘 원도 같은 쪽으로 옮긴다(박쥐가 DartHitShift로 몸 높이를 따라가는 것과 같다).
    private void ApplyFacingOffsets()
    {
        float x = BodyCenterOffsetX;
        if (shadow != null) shadow.localPosition = new Vector3(x / Mathf.Max(0.0001f, visual != null ? visual.lossyScale.x : 1f), shadowBaseY, 0f);
        if (health != null) health.DartHitShift = new Vector2(x, 0f);
    }
}
