using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private GameBalanceConfig config;

    [Header("Aim")]
    [SerializeField] private Camera aimCamera;

    private Rigidbody2D rb;
    private Vector2 moveInput;
    private float currentSpeed;
    private float exhaustionTimer;
    private float sprintSoundTimer;
    private Vector2 lastFootstepPosition;
    private bool footstepTracking;
    private float footstepDistance = -1f;

    /// <summary>마우스가 가리키는 방향(월드 기준, 정규화된 벡터). 무기 조준, 시야 범위 등에서 사용하세요.</summary>
    public Vector2 LookDirection { get; private set; } = Vector2.up;

    /// <summary>LookDirection을 각도(degrees, atan2 기준)로 표현한 값.</summary>
    public float LookAngle => Mathf.Atan2(LookDirection.y, LookDirection.x) * Mathf.Rad2Deg;

    public float MaxStamina => config != null ? config.maxStamina : 70f;
    public float Stamina { get; private set; }
    public bool IsSprinting { get; private set; }
    /// <summary>탈진 중(스태미나가 0이 된 뒤 달리기가 막힌 동안)인지. 읽기 전용 - 체력·스태미나 HUD가 탈진 그림을 고를 때 쓴다.</summary>
    public bool IsExhausted => exhaustionTimer > 0f;

    // new PhysicsMaterial2D(...)로 매번 새로 만들면 씬을 오갈 때마다(트럭↔마을↔보호소 왕복) Player가
    // 새로 생성될 때마다 새 네이티브 에셋이 생겨 GC가 따라잡을 때까지 누적된다. 값이 항상 동일하므로
    // 한 번만 만들어 재사용한다.
    private static PhysicsMaterial2D sharedNoFrictionMaterial;

    private static PhysicsMaterial2D NoFrictionMaterial =>
        sharedNoFrictionMaterial != null
            ? sharedNoFrictionMaterial
            : sharedNoFrictionMaterial = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        // 벽 콜라이더 모서리를 스칠 때 마찰로 인해 미세하게 걸리는(corner-catching) 떨림을 없애기 위해 무마찰 재질을 사용한다.
        rb.sharedMaterial = NoFrictionMaterial;

        if (aimCamera == null) aimCamera = Camera.main;

        Stamina = MaxStamina;
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null)
        {
            moveInput = Vector2.zero;
        }
        else
        {
            float x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
            float y = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
            moveInput = new Vector2(x, y).normalized;
        }

        UpdateStamina(kb);
        UpdateLookDirection();
        UpdateSprintSound();
    }

    // 스프린트로 실제 이동 중일 때만(제자리에서 Shift만 누르고 있는 경우는 제외) 일정 주기로
    // SoundEvents를 발생시켜, 소리반응형 몬스터(SoundReactiveMonsterAI)가 동물 울음소리보다
    // 약한 강도(sprintSoundIntensity)로 감지할 수 있게 한다.
    private void UpdateSprintSound()
    {
        if (!IsSprinting || moveInput.sqrMagnitude <= 0.0001f)
        {
            sprintSoundTimer = 0f;
            return;
        }

        sprintSoundTimer += Time.deltaTime;
        float interval = config != null ? config.sprintSoundInterval : 0.5f;
        if (sprintSoundTimer < interval) return;

        sprintSoundTimer -= interval;
        float intensity = config != null ? config.sprintSoundIntensity : 0.3f;
        SoundEvents.Emit(transform.position, intensity);
    }

    private void UpdateStamina(Keyboard kb)
    {
        bool sprintKeyHeld = kb != null && kb.leftShiftKey.isPressed;

        if (exhaustionTimer > 0f) exhaustionTimer -= Time.deltaTime;

        IsSprinting = sprintKeyHeld && exhaustionTimer <= 0f && Stamina > 0f;

        if (IsSprinting)
        {
            float baseDrainPerSecond = config != null ? config.sprintStaminaDrainPerSecond : 25f;
            float drainMultiplier = config != null && GameManager.Instance != null
                ? config.GetClassStaminaDrainMultiplier(GameManager.Instance.CurrentClass)
                : 1f;
            Stamina -= baseDrainPerSecond * drainMultiplier * Time.deltaTime;

            if (Stamina <= 0f)
            {
                Stamina = 0f;
                IsSprinting = false;
                exhaustionTimer = config != null ? config.staminaExhaustionCooldown : 1.5f;
            }
        }
        else
        {
            float regenPerSecond = config != null ? config.staminaRegenPerSecond : 12f;
            Stamina = Mathf.Min(MaxStamina, Stamina + regenPerSecond * Time.deltaTime);
        }

        // 위에서 이미 0/최대치로 정확히 맞춰주지만, 혹시 모를 부동소수점 오차나 향후 변경으로
        // 범위를 벗어나는 값이 생기지 않도록 마지막에 한 번 더 강제한다.
        Stamina = Mathf.Clamp(Stamina, 0f, MaxStamina);

        currentSpeed = IsSprinting ? SprintSpeed : WalkSpeed;
    }

    /// <summary>지금 클래스와 패시브로 계산한 걷기 속도: playerMoveSpeed x 클래스 이동속도 배율 x 패시브 이동속도 배율.</summary>
    public float WalkSpeed
    {
        get
        {
            float classMoveMultiplier = config != null && GameManager.Instance != null
                ? config.GetClassMoveSpeedMultiplier(GameManager.Instance.CurrentClass)
                : 1f;
            return (config != null ? config.playerMoveSpeed : 3.75f) * classMoveMultiplier * PassiveEffects.MoveSpeedMultiplier;
        }
    }

    /// <summary>스프린트 속도: 걷기 속도 x 클래스 스프린트 배율 - 걷기 속도에서 파생되므로 패시브 배율도 함께 붙는다.</summary>
    public float SprintSpeed
    {
        get
        {
            float classSprintMultiplier = config != null && GameManager.Instance != null
                ? config.GetClassSprintSpeedMultiplier(GameManager.Instance.CurrentClass)
                : 1.25f;
            return WalkSpeed * classSprintMultiplier;
        }
    }

    private void UpdateLookDirection()
    {
        // 일시정지 중에는 바라보는 방향(=부채꼴 시야 방향, PlayerVision)을 마지막 값 그대로 고정한다.
        Mouse mouse = GameplayInput.IsBlocked ? null : Mouse.current;
        if (mouse == null || aimCamera == null) return;

        Vector2 screenPos = mouse.position.ReadValue();
        Vector3 worldPos = aimCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, aimCamera.nearClipPlane));
        Vector2 direction = (Vector2)worldPos - (Vector2)transform.position;

        if (direction.sqrMagnitude < 0.0001f) return;

        LookDirection = direction.normalized;
    }

    private float FootstepStride => config != null ? Mathf.Max(0.1f, config.footstepStrideLength) : 1.6f;

    // 들리는 발소리: 실제로 움직인 거리를 세어 footstepStrideLength마다 한 번 AudioManager.PlayFootstep(발밑 바닥에 맞는 걷기·달리기 소리)을 낸다.
    // 거리로 세므로 간격이 걷기·달리기 속도(클래스·패시브 배율 포함)에 맞춰지고, 벽에 막혀 제자리면 소리가 나지 않는다.
    // 몬스터가 듣는 SoundEvents(UpdateSprintSound)와는 따로다 - 이 소리는 Emit하지 않는다.
    private void UpdateFootsteps()
    {
        Vector2 position = rb.position;
        float stride = FootstepStride;
        if (!footstepTracking || footstepDistance < 0f)
        {
            lastFootstepPosition = position;
            footstepTracking = true;
            footstepDistance = stride * 0.5f;
            return;
        }

        float moved = Vector2.Distance(position, lastFootstepPosition);
        lastFootstepPosition = position;
        // 멈추면 다음 걸음은 반 걸음만 가면 바로 나게 되돌린다(걷기 시작하자마자 첫 발소리).
        if (moveInput.sqrMagnitude <= 0.0001f)
        {
            footstepDistance = stride * 0.5f;
            return;
        }
        // 장면 이동·위치 옮기기처럼 한 번에 크게 옮겨진 것은 걸음으로 세지 않는다.
        if (moved > SprintSpeed * Time.fixedDeltaTime * 3f + 0.01f) return;

        footstepDistance += moved;
        if (footstepDistance < stride) return;
        footstepDistance = Mathf.Min(footstepDistance - stride, stride);
        AudioManager.Instance?.PlayFootstep(position, IsSprinting);
    }

    private void FixedUpdate()
    {
        UpdateFootsteps();
        rb.MovePosition(rb.position + moveInput * currentSpeed * Time.fixedDeltaTime);

        // 몸통 스프라이트(player_base.png)가 기본적으로 +X(오른쪽) 방향을 바라보도록 그려져 있어서,
        // atan2 기준인 LookAngle을 별도 각도 보정 없이 그대로 회전에 사용할 수 있다. WASD 이동
        // (moveInput 기반 MovePosition)과는 완전히 분리된 값이라, 다른 방향을 바라보며 옆으로
        // 이동하는 것도 그대로 가능하다.
        rb.MoveRotation(LookAngle);
    }
}
