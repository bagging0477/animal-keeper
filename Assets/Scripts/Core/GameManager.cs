using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    /// <summary>config가 아직 연결되지 않았을 때만 쓰이는 인벤토리 기본 칸 수.</summary>
    private const int FallbackInventoryBaseSlotCount = 5;

    /// <summary>config가 아직 연결되지 않았을 때만 쓰이는 안전장치용 기본값.</summary>
    private const int FallbackMaxHealth = 100;

    public static int MaxHealth => Instance != null ? Instance.ComputeMaxHealth() : FallbackMaxHealth;

    [SerializeField] private GameBalanceConfig config;
    [SerializeField] private string villageSceneName = "VillageScene";
    [SerializeField] private string truckSceneName = "TruckScene";
    [Tooltip("체력이 0이 되어 그 자리에서 게임 오버가 될 때, 지금 씬에 GameOverPanel이 없으면(마을) 새로 띄울 게임 오버 화면 프리팹.")]
    [SerializeField] private GameOverPanel gameOverPanelPrefab;

    /// <summary>게임을 시작한 뒤로 "다음 날로"를 몇 번 완료했는지(=몇 번째 순찰인지)를 센다. 예전
    /// 3일 주기의 Day처럼 특정 값에서 흐름이 바뀌는 게이트로 쓰이지 않는다 - 순수하게 누적되는
    /// 기록용 값으로, UI 표시와 이후 통계/난이도 조정에 쓰기 위해 존재한다. 1부터 시작해서
    /// ResetDay()가 호출될 때마다(정산 후든, 필드에서 바로든) 1씩 늘어난다.</summary>
    public int CycleCount { get; private set; } = 1;

    /// <summary>밸런스 설정. 자기 config 필드가 없는 컴포넌트(AnimalRescue의 줍기 소리 이벤트 등)가 읽는다.</summary>
    public GameBalanceConfig Config => config;

    /// <summary>오늘(CycleCount)의 목표 마릿수. CycleCount는 ResetDay/ResetGame에서만 바뀌므로 같은 사이클 안에서는 변하지 않는다.</summary>
    public int TargetCount => ComputeTargetCount(CycleCount, config);

    /// <summary>목표 마릿수 = 시작 목표 + (사이클 - 1) x 날마다 늘어나는 양. 사이클 1이 첫날이다.</summary>
    public static int ComputeTargetCount(int cycle, GameBalanceConfig balance)
    {
        int start = balance != null ? balance.targetRescueCount : 3;
        int increase = balance != null ? balance.targetRescueIncreasePerDay : 2;
        return start + (Mathf.Max(1, cycle) - 1) * increase;
    }
    public int TotalCyclesToWin => config != null ? config.totalCyclesToWin : 2;
    public int RescuedCount { get; private set; }
    public int Health { get; private set; }
    public bool IsGameOver { get; private set; }

    /// <summary>TotalCyclesToWin번째 사이클을 목표 달성과 함께 완주하면 true가 된다. true가 되면
    /// ResetDay()를 더 이상 호출하지 않으므로(FinishCycle 참고) CycleCount가 그 값에서 멈춰 있고,
    /// ResetGame()으로 완전히 다시 시작하기 전까지는 다음 사이클로 넘어가지 않는다.</summary>
    public bool IsGameWon { get; private set; }

    // ===================== 마을 시간 =====================

    /// <summary>마을 시간 구간 수(1~5구간).</summary>
    public const int VillagePhaseCount = 5;

    /// <summary>config가 없거나 값 개수가 5개가 아닐 때 쓰는 구간 시작 시각(초).</summary>
    private static readonly float[] FallbackVillagePhaseStartSeconds = { 0f, 180f, 360f, 540f, 600f };

    /// <summary>오늘 마을 시간(초). VillageScene에 있는 동안 흐르고(일시정지 timeScale 0이면 멈춤), 오늘 마을에 한 번 들어간 뒤로는
    /// TruckScene에 있는 동안에도 계속 흐른다(TruckVillageTimeDelta - 일시정지·튜토리얼 멈춤 화면·첫 만남 카드 동안만 멈추고, 상점·소파 메뉴가
    /// timeScale 0으로 멈춰 둔 동안에도 실제 시간으로 흐른다). 날이 시작된 뒤 처음 마을에 들어가기 전 트럭, 타이틀·클래스 선택·보호소에서는 흐르지 않는다.
    /// ResetDay/ResetGame에서만 0이 된다. 시간 때문에 생기는 패배 규칙은 없다.</summary>
    public float VillageTime { get; private set; }

    /// <summary>지금 몇 번째 구간인지(1~5). VillageTime으로만 정해지고, 5구간(마지막 시작 시각 이후)은 계속 유지된다.</summary>
    public int VillagePhase { get; private set; } = 1;

    /// <summary>마을(또는 마을에 다녀온 뒤의 트럭)에서 시간이 흘러 구간이 바뀐 순간에 새 구간 번호(2~5)로 한 번 난다. 한 프레임에 여러 구간을 건너뛰면 마지막 구간으로
    /// 한 번만 난다. 재진입·ResetDay·ResetGame에서는 나지 않는다. 구독하는 곳은 OnDisable에서 해제해야 한다.</summary>
    public static event System.Action<int> OnVillagePhaseChanged;

    // 도메인 리로드를 끈 에디터(Enter Play Mode Options)에서 이전 Play의 구독이 남지 않게 한다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetVillagePhaseListeners() => OnVillagePhaseChanged = null;

    private static float[] VillagePhaseStarts(GameBalanceConfig balance) =>
        balance != null && balance.villagePhaseStartSeconds != null && balance.villagePhaseStartSeconds.Length == VillagePhaseCount
            ? balance.villagePhaseStartSeconds
            : FallbackVillagePhaseStartSeconds;

    /// <summary>phase(1~5) 구간이 시작하는 마을 시각(초). ComputeVillagePhase와 같은 값(설정이 없거나 개수가 다르면 기본값)을 쓴다.</summary>
    public static float GetVillagePhaseStartSeconds(int phase, GameBalanceConfig balance)
    {
        float[] starts = VillagePhaseStarts(balance);
        return starts[Mathf.Clamp(phase - 1, 0, starts.Length - 1)];
    }

    /// <summary>누적 시각(초)이 몇 번째 구간인지. 사이클과 무관하다.</summary>
    public static int ComputeVillagePhase(float seconds, GameBalanceConfig balance)
    {
        float[] starts = VillagePhaseStarts(balance);
        int phase = 1;
        for (int i = 1; i < starts.Length; i++)
        {
            if (seconds >= starts[i]) phase = i + 1;
        }
        return phase;
    }

    /// <summary>오늘 마을에 한 번이라도 들어갔는지. 들어간 뒤로는 트럭에서도 마을 시간이 흐른다. ResetDay/ResetGame에서 false.</summary>
    public bool VillageEnteredToday { get; private set; }

    /// <summary>트럭에서 한 프레임에 더할 마을 시간의 최대값(초) - 상점 메뉴 중 실제 시간으로 셀 때 프레임이 멈췄다 풀려도 크게 건너뛰지 않게.</summary>
    private const float MaxTruckUnscaledDelta = 0.1f;

    private void Update()
    {
        string scene = SceneManager.GetActiveScene().name;
        float dt;
        if (scene == villageSceneName)
        {
            VillageEnteredToday = true;
            dt = Time.deltaTime;
        }
        else if (scene == truckSceneName && VillageEnteredToday)
        {
            dt = TruckVillageTimeDelta();
            if (dt <= 0f) return;
        }
        else return;

        VillageTime += dt;
        int phase = ComputeVillagePhase(VillageTime, config);
        if (phase != VillagePhase)
        {
            VillagePhase = phase;
            OnVillagePhaseChanged?.Invoke(phase);
        }
        // 트럭에 있는 동안에도 시간 소환 간격 타이머가 마을 시간과 같이 흐른다(소환은 마을에 돌아왔을 때 한다).
        if (scene == truckSceneName && villageSpawner != null) villageSpawner.AdvanceWhileAway(dt);
    }

    /// <summary>트럭에서 이번 프레임에 흐를 마을 시간. ESC 일시정지·튜토리얼 멈춤 화면·첫 만남 카드 동안은 0.
    /// 상점·소파 메뉴가 timeScale 0으로 멈춰 둔 동안은 실제 시간(unscaled)으로 흐르고, 그 밖에 timeScale 0(게임 오버·클리어 패널 등)이면 0.</summary>
    public static float TruckVillageTimeDelta()
    {
        if (PauseMenu.IsPaused || TutorialGuide.BlocksInput || MonsterEncounterCard.BlocksInput) return 0f;
        if (Time.timeScale > 0f) return Time.deltaTime;
        if (ShopMenuUI.IsOpen || TruckHubMenuOpen()) return Mathf.Min(Time.unscaledDeltaTime, MaxTruckUnscaledDelta);
        return 0f;
    }

    private static bool TruckHubMenuOpen()
    {
        TruckHubPoint hub = Object.FindAnyObjectByType<TruckHubPoint>();
        return hub != null && (hub.IsMenuOpen || hub.IsConfirmOpen);
    }

    private void ResetVillageTime()
    {
        VillageTime = 0f;
        VillagePhase = 1;
        VillageEnteredToday = false;
    }

    /// <summary>오늘의 구간별 추가 몬스터 소환 기록(VillageMonsterSpawner). 같은 Day 재진입에서는 유지되고 ResetDay/ResetGame에서 비워진다.</summary>
    public VillageSpawnRecord VillageSpawns { get; } = new VillageSpawnRecord();

    private int ComputeMaxHealth()
    {
        int baseHealth = config != null ? config.playerMaxHealth : FallbackMaxHealth;
        int percent = config != null ? config.GetClassMaxHealthPercent(CurrentClass) : 100;
        return Mathf.Max(1, Mathf.RoundToInt(baseHealth * (percent / 100f)));
    }

    private readonly List<int> cargoWeights = new List<int>();

    private readonly HashSet<string> rescuedAnimalIdsToday = new HashSet<string>();

    public bool IsAnimalRescuedToday(string animalId) => rescuedAnimalIdsToday.Contains(animalId);

    public void MarkAnimalRescuedToday(string animalId) => rescuedAnimalIdsToday.Add(animalId);

    /// <summary>납품하지 않고 아직 인벤토리에 들고만 있는 동물인지. 트럭에 들렀다가(납품하지 않고)
    /// 마을로 되돌아오면 VillageMapGenerator가 맵을 통째로 새로 생성하면서 같은 동물을 또 Instantiate
    /// 하는데, rescuedAnimalIdsToday는 실제 납품(TryDeliverSelectedAnimal) 시점에만 기록되므로 이 값만
    /// 보면 "이미 주웠지만 아직 안 판" 동물이 중복 스폰되는 것처럼 보였다 - AnimalRescue.Awake는
    /// 이 둘을 함께 확인해야 한다.</summary>
    public bool IsAnimalCurrentlyHeld(string animalId)
    {
        foreach (InventorySlotData slot in inventorySlots)
        {
            if (slot.Type == InventoryItemType.Animal && slot.AnimalId == animalId) return true;
        }
        return false;
    }

    private struct AnimalFieldState
    {
        public Vector3 Position;
        public bool WasFleeing;
    }

    // 오늘 아직 못 잡은 동물이 트럭에 갔다 왔을 때도 "떠날 당시 마지막 위치"에서 이어지도록 기억해둔다.
    // VillageMapGenerator가 같은 시드로 맵을 통째로 다시 만들 때 이 값을 찾아 스폰 위치를 덮어쓴다.
    private readonly Dictionary<string, AnimalFieldState> animalFieldStates = new Dictionary<string, AnimalFieldState>();

    /// <summary>AnimalRescue.OnDestroy에서(VillageScene이 언로드되기 직전) 호출된다 - 이 시점에는
    /// 아직 모든 동물의 Transform이 살아있어 각자 자기 위치를 안전하게 남길 수 있다.</summary>
    public void SaveAnimalFieldState(string animalId, Vector3 position, bool wasFleeing) =>
        animalFieldStates[animalId] = new AnimalFieldState { Position = position, WasFleeing = wasFleeing };

    public bool TryGetAnimalFieldState(string animalId, out Vector3 position, out bool wasFleeing)
    {
        if (animalFieldStates.TryGetValue(animalId, out AnimalFieldState saved))
        {
            position = saved.Position;
            wasFleeing = saved.WasFleeing;
            return true;
        }
        position = default;
        wasFleeing = false;
        return false;
    }

    // 처치했지만 아직 줍지 않은 늑대 시체의 자리(NavMesh 좌표). 같은 Day에 마을로 다시 들어오면 MonsterCorpsePickup이
    // 같은 Id로 새로 생긴 늑대를 이 자리의 시체로 되돌린다. 납품했거나 들고 있는 시체는 동물과 같이 Id 기록으로 다시 나오지 않는다.
    private readonly Dictionary<string, Vector3> monsterCorpsePositions = new Dictionary<string, Vector3>();

    /// <summary>MonsterCorpsePickup.OnDestroy에서(VillageScene이 언로드되기 직전) 줍지 않은 시체의 자리를 남긴다.</summary>
    public void SaveMonsterCorpse(string monsterId, Vector3 position) => monsterCorpsePositions[monsterId] = position;

    public bool TryGetMonsterCorpse(string monsterId, out Vector3 position) => monsterCorpsePositions.TryGetValue(monsterId, out position);

    /// <summary>시체를 주워 인벤토리에 넣는 순간 그 자리 기록을 지운다 - 주운 뒤 버려도 예전 자리에 다시 나타나지 않게.</summary>
    public void ForgetMonsterCorpse(string monsterId) => monsterCorpsePositions.Remove(monsterId);

    public int TotalWeight
    {
        get
        {
            int sum = 0;
            foreach (int weight in cargoWeights) sum += weight;
            return sum;
        }
    }

    public void AddCargo(int weight)
    {
        cargoWeights.Add(weight);
        RescuedCount++;
    }

    /// <summary>"오늘"을 마무리하고 다음 순찰(사이클)로 넘어간다 - ShelterScene의 출구(ShelterExitPoint,
    /// FinishCycle 참고)에서만 호출된다. 예전처럼 Day가 1→2→3으로 누적되며 3일째에만 보호소로 갈 수
    /// 있던 게이트는 없고, 매번 "오늘"만 있는 구조라 항상 이 한 메서드로 오늘 상태를 리셋하면서
    /// CycleCount만 늘린다.</summary>
    public void ResetDay()
    {
        CycleCount++;
        RescuedCount = 0;
        rescuedAnimalIdsToday.Clear();
        animalFieldStates.Clear();
        monsterCorpsePositions.Clear();
        Health = MaxHealth;
        gameSessionSeedInitialized = false;
        ResetVillageTime();
        VillageSpawns.Clear();

        // HasSettledCargo는 "이번 사이클에 이미 정산했는지"를 막는 가드다(ShelterScene ↔
        // ClassSelectScene을 오가도 SettleCargo가 중복 호출되지 않게). 예전엔 게임당 보호소를
        // 딱 한 번만 방문했으니 문제가 없었지만, 이제 사이클마다 반복 방문하므로 여기서 매번
        // 새로 열어주지 않으면 두 번째 사이클부터는 SettleCargo 자체가 다시는 실행되지 않는다.
        HasSettledCargo = false;
        LastSettlementResult = default;
    }

    public void ResetGame()
    {
        CycleCount = 1;
        rescuedAnimalIdsToday.Clear();
        animalFieldStates.Clear();
        monsterCorpsePositions.Clear();
        Mileage = 0;
        cargoWeights.Clear();
        RescuedCount = 0;
        unlockedClasses.Clear();
        CurrentClass = PlayerClass.Scout;
        Health = MaxHealth;
        TranquilizerAmmo = 0;
        IsGameOver = false;
        IsGameWon = false;
        gameSessionSeedInitialized = false;
        ResetVillageTime();
        VillageSpawns.Clear();
        // 패시브를 먼저 비워야 ResetInventory가 추가 칸 없이 기본 칸 수로 다시 만든다.
        Passives.Clear();
        ResetInventory();
        HasSettledCargo = false;
        LastSettlementResult = default;
        NeedsStartingClassSelection = true;
        // 지금 마을에 있다면 씬을 떠나며 옛 맵 자리가 다시 저장되므로, 다음 씬을 불러온 뒤 한 번 더 비운다(ClearFieldRecordsAfterNewGameSceneLoad).
        clearFieldRecordsOnNextSceneLoad = true;
    }

    private bool clearFieldRecordsOnNextSceneLoad;
    private VillageMonsterSpawner villageSpawner;

    /// <summary>이번 판에 산 패시브. ResetDay()("다음 날로")와 씬 전환에서는 유지되고 ResetGame()에서만 비워진다.
    /// 효과는 PassiveEffects로 조회한다.</summary>
    public RunPassives Passives { get; } = new RunPassives();

    /// <summary>마일리지를 내고 패시브를 1회 산다. 이미 maxPurchases번 샀거나 마일리지가 모자라면 아무것도 바꾸지 않고
    /// false - 마일리지 차감과 패시브 추가는 항상 함께 일어난다.</summary>
    public bool TryPurchasePassive(PassiveDefinition passive, int price, int maxPurchases)
    {
        if (passive == null || Passives.GetPurchaseCount(passive) >= maxPurchases) return false;
        if (!TrySpendMileage(price)) return false;

        Passives.Add(passive);
        GrowInventoryToCapacity();
        return true;
    }

    /// <summary>true면 TruckScene(첫 순찰)에 들어가기 전에 반드시 ClassSelectScene에서 시작 클래스를
    /// 골라야 한다 - 새 게임을 막 시작했거나 ResetGame()으로 재시작한 직후에만 켜진다. ResetDay()("다음
    /// 날로")는 마일리지/해금 클래스를 그대로 유지하는 소프트 리셋이라 여기 포함되지 않는다 - 이미
    /// 고른 클래스를 잃지 않으므로 다시 고를 필요가 없다.</summary>
    public bool NeedsStartingClassSelection { get; private set; } = true;

    /// <summary>시작 시 무료 선택을 마친다. 이 시점의 CurrentClass(스탠드를 하나도 안 골랐다면 기본값인
    /// 스카우트)를 그대로 무료 해금 처리해서, 어떤 클래스를 골랐든(혹은 아무것도 안 골랐든) 그 클래스는
    /// 이후 다시 값을 지불하지 않고 계속 쓸 수 있게 한다.</summary>
    public void CompleteStartingClassSelection()
    {
        unlockedClasses.Add(CurrentClass);
        NeedsStartingClassSelection = false;
    }

    public void TakeDamage(int amount, string monsterTypeName)
    {
        if (Health <= 0 || amount < 0) return; // 음수 데미지가 체력을 회복시키지 않게 한다

        AudioManager.Instance?.PlayHit();
        HitFeel.PlayerHit(); // 손맛: 흔들림 중 + 몸 빨강 깜빡임·그림 멈춤
        Health = Mathf.Clamp(Health - amount, 0, MaxHealth);
        Debug.Log($"{monsterTypeName} 몬스터에게 당함! 데미지: {amount}%, 남은 체력: {Health}%");

        if (Health <= 0)
        {
            HandlePlayerDown();
        }
    }

    /// <summary>체력이 0이 되면 그 자리에서 바로 게임 패배다(예전에는 동물 칸을 비우고 트럭 씬으로 강제 복귀했다).
    /// 목표 미달 게임 오버(FinishCycle)와 같은 IsGameOver를 켜고, 쓰러짐 소리(AudioManager.PlayPlayerDeath - 목표 미달 실패음과 다르다)와 같은 게임 오버 화면(GameOverPanel.Show →
    /// 밤 배경 트럭 장면 → 기존 화면)을 띄운다. 씬은 바꾸지 않고, 인벤토리·사이클도 건드리지 않는다(다시 시작 버튼의 ResetGame이 모두 초기화한다).</summary>
    private void HandlePlayerDown()
    {
        if (IsGameOver || IsGameWon) return;
        IsGameOver = true;
        Debug.Log("체력 0: 게임 오버");
        AudioManager.Instance?.PlayPlayerDeath();
        GameOverPanel panel = FindOrCreateGameOverPanel();
        if (panel != null) panel.Show();
        else Debug.LogWarning("GameManager: 게임 오버 화면(GameOverPanel)을 띄울 수 없습니다 - gameOverPanelPrefab이 비어 있습니다.");
    }

    /// <summary>지금 씬의 GameOverPanel(트럭·보호소에는 씬에 있다). 없으면(마을) 자기 오버레이 Canvas를 만들어 프리팹을 띄운다.
    /// Canvas는 씬 UI와 같은 2240x1260 기준(Match 0.5)이고, 버튼을 누를 수 있게 EventSystem이 없으면 함께 만든다.</summary>
    private GameOverPanel FindOrCreateGameOverPanel()
    {
        Scene active = SceneManager.GetActiveScene();
        foreach (GameOverPanel p in FindObjectsByType<GameOverPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (p.gameObject.scene == active) return p;
        }
        if (gameOverPanelPrefab == null) return null;

        var canvasGo = new GameObject("GameOverCanvas", typeof(RectTransform));
        SceneManager.MoveGameObjectToScene(canvasGo, active);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900; // HUD·말풍선·자막 위, 일시정지 메뉴(1000) 아래
        UnityEngine.UI.CanvasScaler scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(2240f, 1260f);
        scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        if (UnityEngine.EventSystems.EventSystem.current == null && FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            SceneManager.MoveGameObjectToScene(es, active);
        }
        GameOverPanel panel = Instantiate(gameOverPanelPrefab, canvasGo.transform, false);
        panel.name = gameOverPanelPrefab.name;
        return panel;
    }

    public int Mileage { get; private set; }

    public struct SettlementResult
    {
        public int TotalWeight;
        public int PricePerWeight;
        public int BaseMileage;
    }

    /// <summary>ShelterScene에 처음 들어왔을 때 이미 정산했는지 여부. ClassSelectScene을 거쳐
    /// ShelterScene으로 다시 돌아왔을 때 SettleCargo를 또 호출하지 않게 막는 가드로 쓰인다.
    /// (예전에는 이 값을 ShelterSettlement의 static 필드로 뒀는데, 에디터에서 Play를 여러 번
    /// 껐다 켜는 동안 static이 초기화되지 않고 남아있는 경우가 있어 실제 정산이 조용히 건너뛰어지는
    /// 버그가 있었다 - DontDestroyOnLoad로 살아있는 GameManager 인스턴스 필드로 옮겨서, 매 Play마다
    /// 새 GameManager가 만들어질 때 확실히 초기화되게 했다.)</summary>
    public bool HasSettledCargo { get; private set; }
    public SettlementResult LastSettlementResult { get; private set; }

    /// <summary>보호소에 들어갈 때마다(하루에 여러 번 왕복 가능) 그 시점까지 실은 화물만 마일리지로
    /// 바꾼다. 목표 달성/게임 오버 판정은 여기서 하지 않는다 - 그 판정은 "오늘"이 실제로 끝나는
    /// 시점(FinishCycle, "다음 날로" 클릭)에만 한다. 예전엔 여기서 곧바로 판정까지 했는데, 하루에
    /// 여러 번 보호소를 들르는 게 가능해지면서 화물을 일부만 팔러 잠깐 들른 것도 "오늘 최종 판정"으로
    /// 취급되는 문제가 있었다 - 예를 들어 목표 3마리 중 2마리만 팔고 다시 나가 마저 채우려 했는데,
    /// 그 잠깐의 방문만으로 미달성 게임 오버가 나버렸다.</summary>
    public SettlementResult SettleCargo(int pricePerWeight)
    {
        int totalWeight = TotalWeight;
        int baseMileage = totalWeight * pricePerWeight;

        Mileage = Mathf.Max(0, Mileage + baseMileage);
        cargoWeights.Clear();
        // RescuedCount는 여기서 초기화하지 않는다 - 오늘 목표 달성 여부는 하루 동안(여러 번의 정산에
        // 걸쳐) 누적 구조한 마릿수로 판정해야 하므로, FinishCycle이 하루를 마감할 때만 초기화한다.

        SettlementResult result = new SettlementResult
        {
            TotalWeight = totalWeight,
            PricePerWeight = pricePerWeight,
            BaseMileage = baseMileage
        };

        HasSettledCargo = true;
        LastSettlementResult = result;
        return result;
    }

    public struct CycleOutcome
    {
        public bool TargetMet;
        public int BonusMileage;
        public bool GameWon;
    }

    /// <summary>"오늘"을 실제로 마감할 때 목표 달성 여부를 판정한다 - 오늘 누적 구조한 마릿수(RescuedCount)
    /// 기준으로 딱 한 번만 판정한다. 성공(목표 달성)은 ShelterScene의 출구(ShelterExitPoint, 보호소에서
    /// 정산/쇼핑까지 마친 뒤)에서 호출되고, 실패(목표 미달)는 이미 그 시점에 확정된 결과라 보호소에
    /// 들어가기 전인 TruckScene의 소파 허브(TruckHubPoint)에서 곧바로 호출된다. TotalCyclesToWin번째 사이클을 목표
    /// 달성과 함께 완주했다면 게임 클리어로 끝내고 ResetDay()를 부르지 않는다(CycleCount가 그 값에
    /// 멈춰서, ResetGame() 전까지 다음 사이클로 자동 진행되지 않는다) - 그 외에는 평소처럼 ResetDay()로
    /// 다음 사이클을 시작한다.</summary>
    public CycleOutcome FinishCycle()
    {
        // 이미 게임 오버/클리어로 끝난 판에서 다시 불리면(중복 입력 등) 보너스 마일리지가 또 지급되지 않게 그대로 돌려준다.
        if (IsGameOver || IsGameWon)
        {
            return new CycleOutcome { TargetMet = IsGameWon, BonusMileage = 0, GameWon = IsGameWon };
        }

        bool targetMet = RescuedCount >= TargetCount;
        int bonus = 0;
        if (targetMet)
        {
            bonus = config != null ? config.targetBonusMileage : 50;
            Mileage = Mathf.Max(0, Mileage + bonus);
        }

        // ResetDay()가 아직 돌기 전이라 CycleCount는 "지금 막 끝낸" 사이클 번호 그대로다 - 그
        // 사이클에서 목표까지 달성했다면 마지막 사이클을 완주한 것이다.
        bool gameWon = targetMet && CycleCount >= TotalCyclesToWin;

        IsGameOver = !targetMet;
        IsGameWon = gameWon;

        // 실패(!targetMet)했을 때는 ResetDay()를 부르지 않는다 - 이 경우 IsGameOver가 true가 되어
        // 게임 오버 화면으로만 재개되므로(ResetGame()이 전체를 다시 초기화한다), 그 사이에 CycleCount가
        // 조용히 넘어가거나 Health/RescuedCount가 미리 리셋되는 것은 실제로 아무 의미가 없고, "실패한
        // 사이클인데 내부적으로는 이미 다음 사이클로 넘어가 있다"는 혼란만 남긴다.
        if (targetMet && !gameWon) ResetDay();

        return new CycleOutcome { TargetMet = targetMet, BonusMileage = bonus, GameWon = gameWon };
    }

    public bool TrySpendMileage(int amount)
    {
        // 설정 실수로 가격이 음수가 되면 "지불"이 오히려 마일리지를 늘리게 된다 - 거절한다.
        if (amount < 0)
        {
            Debug.LogWarning($"GameManager.TrySpendMileage: 음수 금액({amount})은 지불할 수 없다.");
            return false;
        }
        if (amount > Mileage) return false;
        Mileage = Mathf.Max(0, Mileage - amount);
        return true;
    }

    private readonly HashSet<PlayerClass> unlockedClasses = new HashSet<PlayerClass>();
    public PlayerClass CurrentClass { get; private set; } = PlayerClass.Scout;

    /// <summary>현재 장착 중인 클래스의 고정 무기.</summary>
    public WeaponType EquippedWeapon => GetWeaponForClass(CurrentClass);

    /// <summary>클래스별 고정 무기. 스카우트는 무기 없음, 트래퍼는 근접(포획망), 거너는 원거리(마취총)만 쓴다.
    /// static이라 ClassInteractPoint 같은 곳에서 아직 장착하지 않은(현재 클래스가 아닌) 다른 클래스의
    /// 무기를 미리 보여줄 때도 이 한 곳의 매핑을 그대로 재사용할 수 있다.</summary>
    public static WeaponType GetWeaponForClass(PlayerClass playerClass) => playerClass switch
    {
        PlayerClass.Trapper => WeaponType.Net,
        PlayerClass.Gunner => WeaponType.TranquilizerGun,
        _ => WeaponType.None
    };

    public bool IsClassUnlocked(PlayerClass playerClass) => unlockedClasses.Contains(playerClass);

    public int TranquilizerAmmo { get; private set; }
    public int MaxTranquilizerAmmo => config != null ? config.tranquilizerMaxAmmo : 10;

    /// <summary>마일리지를 소모해 클래스를 해금한다(장착은 하지 않음). 이미 해금된 클래스(시작 시 무료로
    /// 고른 클래스 포함)는 대상이 될 수 없다.</summary>
    public bool PurchaseClass(PlayerClass playerClass)
    {
        if (unlockedClasses.Contains(playerClass)) return false;

        int price = config != null ? config.GetClassUnlockPrice(playerClass) : 0;
        if (!TrySpendMileage(price)) return false;

        unlockedClasses.Add(playerClass);
        return true;
    }

    /// <summary>시작 시 무료 클래스 선택(NeedsStartingClassSelection)에서만 쓰인다 - 마일리지를 전혀
    /// 건드리지 않고 바로 해금한다. PurchaseClass와 달리 가격 확인/차감이 없다. 무료 선택은 하나뿐이라,
    /// 다른 스탠드를 다시 고르면 직전 무료 선택을 대체한다 - 그대로 누적하면 스탠드를 돌며 E만 눌러
    /// 모든 클래스를 공짜로 해금할 수 있었다.</summary>
    public bool UnlockClassFree(PlayerClass playerClass)
    {
        if (unlockedClasses.Contains(playerClass)) return false;

        if (NeedsStartingClassSelection) unlockedClasses.Clear();
        unlockedClasses.Add(playerClass);
        return true;
    }

    /// <summary>이미 해금된 클래스를 현재 클래스로 장착한다. 체력은 새 클래스의 최대 체력으로 채워지고,
    /// 거너를 처음 장착할 때는 마취총 탄약을 시작 수량만큼 지급한다.</summary>
    public bool SelectClass(PlayerClass playerClass)
    {
        if (!IsClassUnlocked(playerClass)) return false;

        CurrentClass = playerClass;
        Health = MaxHealth;

        if (playerClass == PlayerClass.Gunner && TranquilizerAmmo <= 0)
        {
            int startingAmmo = config != null ? config.tranquilizerStartingAmmo : 3;
            TranquilizerAmmo = Mathf.Clamp(startingAmmo, 0, MaxTranquilizerAmmo);
        }

        return true;
    }

    public bool TryConsumeTranquilizerAmmo()
    {
        if (TranquilizerAmmo <= 0) return false;
        TranquilizerAmmo = Mathf.Max(0, TranquilizerAmmo - 1);
        return true;
    }

    public bool TryPurchaseTranquilizerAmmo(int price, int refillAmount)
    {
        if (!TrySpendMileage(price)) return false;

        TranquilizerAmmo = Mathf.Clamp(TranquilizerAmmo + refillAmount, 0, MaxTranquilizerAmmo);
        return true;
    }

    // 인벤토리: 동물/지뢰/폭탄이 전부 이 슬롯을 공유해서 나눠 쓴다. 같은 종류라도 절대
    // 합쳐지지 않고 슬롯 하나에 1개씩만 들어가므로, 개수가 아니라 점유된 슬롯 수가 곧 소지량이다.
    // 칸 수는 이 리스트 길이 하나뿐이다(InventorySlotCount) - 기본 칸 수(GameBalanceConfig) + 패시브 추가 칸으로
    // 늘어나기만 하고, 줄어드는 것은 새 게임(ResetGame → ResetInventory)뿐이다.
    private readonly List<InventorySlotData> inventorySlots = new List<InventorySlotData>();

    /// <summary>지금 인벤토리 칸 수. 슬롯 수가 필요한 곳(숫자키, UI, 범위 확인)은 모두 이 값을 읽는다.</summary>
    public int InventorySlotCount => inventorySlots.Count;

    private int InventoryCapacityTarget =>
        Mathf.Max(1, (config != null ? config.inventoryBaseSlotCount : FallbackInventoryBaseSlotCount) + PassiveEffects.ExtraInventorySlots);

    /// <summary>패시브로 칸 수가 늘었으면 뒤에 빈 칸을 붙인다. 기존 칸의 아이템과 선택 상태는 그대로 둔다.
    /// 목표가 지금보다 작아도(실행 중 config 값을 줄인 경우 등) 줄이지 않는다 - 칸에 든 아이템을 잃지 않게.</summary>
    private void GrowInventoryToCapacity()
    {
        int target = InventoryCapacityTarget;
        if (target < inventorySlots.Count)
        {
            Debug.LogWarning($"GameManager: 인벤토리 목표 칸 수({target})가 지금({inventorySlots.Count})보다 작다 - 새 게임 전까지는 줄이지 않는다.");
            return;
        }
        while (inventorySlots.Count < target) inventorySlots.Add(InventorySlotData.Empty);
    }

    public int SelectedSlotIndex { get; private set; }

    /// <summary>true면 클래스 고정 무기(트래퍼 포획망/거너 마취총)가 "장착되어 사용 가능한" 상태다.
    /// 숫자 슬롯 선택과 서로 배타적이다 - 무기를 선택하면 숫자 슬롯 아이템은 클릭해도 반응하지
    /// 않고, 숫자키를 누르면 다시 무기가 비활성화된다. SelectedSlotIndex 자체는 그대로 남아있어서,
    /// 무기를 쓰다가 숫자키 없이 돌아와도 G로 버릴 대상(직전에 고르던 일반 슬롯)을 기억한다.</summary>
    public bool IsWeaponSelected { get; private set; }

    public InventorySlotData GetSlot(int index)
    {
        if (index < 0 || index >= inventorySlots.Count)
        {
            Debug.LogWarning($"GameManager.GetSlot: index {index}가 슬롯 범위(0~{inventorySlots.Count - 1})를 벗어났습니다 - 빈 슬롯을 대신 반환합니다.");
            return InventorySlotData.Empty;
        }
        return inventorySlots[index];
    }

    public bool HasInventorySpace => FindEmptySlotIndex() >= 0;

    public void SelectSlot(int index)
    {
        if (index < 0 || index >= InventorySlotCount) return;
        SelectedSlotIndex = index;
        IsWeaponSelected = false;
    }

    public void SelectWeapon()
    {
        IsWeaponSelected = true;
    }

    private int FindEmptySlotIndex()
    {
        for (int i = 0; i < inventorySlots.Count; i++)
        {
            if (inventorySlots[i].Type == InventoryItemType.None) return i;
        }
        return -1;
    }

    private bool TryAddItem(InventorySlotData item)
    {
        int index = FindEmptySlotIndex();
        if (index < 0)
        {
            Debug.Log("인벤토리가 가득 찼습니다");
            return false;
        }

        inventorySlots[index] = item;
        return true;
    }

    public bool TryAddAnimal(string animalId, int weight, AnimalBehaviorKind kind, Sprite icon, AnimalRescue sourcePrefab = null) =>
        TryAddItem(new InventorySlotData { Type = InventoryItemType.Animal, AnimalId = animalId, AnimalWeight = weight, AnimalKind = kind, Icon = icon, AnimalPrefab = sourcePrefab });

    /// <summary>몬스터 시체를 동물 칸(AnimalKind.MonsterCorpse)으로 담는다 - 납품·정산은 동물과 같다. monsterPrefab은 내려놓을 때 다시 만들 원래 몬스터다.</summary>
    public bool TryAddMonsterCorpse(string monsterId, int weight, Sprite icon, GameObject monsterPrefab) =>
        TryAddItem(new InventorySlotData { Type = InventoryItemType.Animal, AnimalId = monsterId, AnimalWeight = weight, AnimalKind = AnimalBehaviorKind.MonsterCorpse, Icon = icon, MonsterPrefab = monsterPrefab });

    public bool TryAddMine(Sprite icon = null) => TryAddItem(new InventorySlotData { Type = InventoryItemType.Mine, Icon = icon });

    public bool TryAddBomb(Sprite icon = null) => TryAddItem(new InventorySlotData { Type = InventoryItemType.Bomb, Icon = icon });

    // SelectedSlotIndex는 SelectSlot()이 이미 범위를 검증해서만 대입하므로 사실상 항상 유효하지만,
    // 아래 네 메서드는 그 값을 그대로 배열 인덱스로 쓰는 유일한 지점들이라 각자 한 번 더 확인해둔다 -
    // 그래야 이 값을 설정하는 경로가 나중에 하나 더 생겨도 IndexOutOfRangeException으로 게임이
    // 죽는 대신 조용히 "아무 일도 없음"으로 처리된다.
    private bool IsSelectedSlotIndexValid => SelectedSlotIndex >= 0 && SelectedSlotIndex < inventorySlots.Count;

    /// <summary>선택된 슬롯이 지뢰일 때만 소모한다 - 인벤토리 어딘가에 지뢰가 있어도 선택되어 있지
    /// 않으면 아무 일도 일어나지 않는다.</summary>
    public bool TryUseSelectedMine()
    {
        if (!IsSelectedSlotIndexValid) return false;
        if (inventorySlots[SelectedSlotIndex].Type != InventoryItemType.Mine) return false;
        inventorySlots[SelectedSlotIndex] = InventorySlotData.Empty;
        return true;
    }

    /// <summary>선택된 슬롯이 폭탄일 때만 소모한다. TryUseSelectedMine과 동일한 이유.</summary>
    public bool TryUseSelectedBomb()
    {
        if (!IsSelectedSlotIndexValid) return false;
        if (inventorySlots[SelectedSlotIndex].Type != InventoryItemType.Bomb) return false;
        inventorySlots[SelectedSlotIndex] = InventorySlotData.Empty;
        return true;
    }

    /// <summary>선택된 슬롯이 동물일 때만 납품한다(화물 적재 + 오늘 구조 기록). 선택되지 않은
    /// 슬롯에 동물이 있어도 납품되지 않는다 - 지뢰/폭탄과 동일하게 "선택해야 사용 가능" 규칙을 따른다.</summary>
    public bool TryDeliverSelectedAnimal()
    {
        if (!IsSelectedSlotIndexValid) return false;

        InventorySlotData slot = inventorySlots[SelectedSlotIndex];
        if (slot.Type != InventoryItemType.Animal) return false;

        AddCargo(slot.AnimalWeight);
        MarkAnimalRescuedToday(slot.AnimalId);
        inventorySlots[SelectedSlotIndex] = InventorySlotData.Empty;
        return true;
    }

    /// <summary>인벤토리에 든 동물(몬스터 시체 포함) 칸 수. 지뢰·폭탄은 세지 않는다.</summary>
    public int CarriedAnimalCount
    {
        get
        {
            int count = 0;
            foreach (InventorySlotData slot in inventorySlots)
                if (slot.Type == InventoryItemType.Animal) count++;
            return count;
        }
    }

    /// <summary>선택과 상관없이 인벤토리의 동물(몬스터 시체 포함)을 모두 납품한다. 칸 순서대로 한 마리씩
    /// TryDeliverSelectedAnimal과 같은 처리(화물 적재 + 오늘 구조 기록 + 칸 비우기)를 하므로 마릿수·무게·정산 결과는
    /// 한 마리씩 맡긴 것과 같다. 지뢰·폭탄 칸과 선택 칸은 그대로 둔다. 맡긴 마릿수를 돌려준다.</summary>
    public int DeliverAllAnimals()
    {
        int delivered = 0;
        for (int i = 0; i < inventorySlots.Count; i++)
        {
            InventorySlotData slot = inventorySlots[i];
            if (slot.Type != InventoryItemType.Animal) continue;
            AddCargo(slot.AnimalWeight);
            MarkAnimalRescuedToday(slot.AnimalId);
            inventorySlots[i] = InventorySlotData.Empty;
            LastDeliveredAnimal = slot;
            delivered++;
        }
        return delivered;
    }

    /// <summary>DeliverAllAnimals로 마지막에 넘긴 동물 칸(칸 순서상 마지막). 수의사 대사(ClerkLines)가 종류를 고를 때 쓴다.</summary>
    public InventorySlotData LastDeliveredAnimal { get; private set; }

    /// <summary>현재 선택된 "일반" 슬롯(숫자키 칸)의 아이템을 꺼내 슬롯을 비운다. 무기 슬롯은 이 배열에
    /// 아예 들어있지 않으므로(클래스에 고정된 별도 장비) G로는 절대 버릴 수 없다.</summary>
    public bool TryDropSelectedItem(out InventorySlotData dropped)
    {
        dropped = InventorySlotData.Empty;
        if (!IsSelectedSlotIndexValid) return false;

        dropped = inventorySlots[SelectedSlotIndex];
        if (dropped.Type == InventoryItemType.None) return false;

        inventorySlots[SelectedSlotIndex] = InventorySlotData.Empty;
        return true;
    }

    /// <summary>새 게임용으로 인벤토리를 기본 칸 수(+ 남아 있는 패시브 추가 칸)의 빈 칸으로 다시 만든다 - 칸 수가 줄어드는
    /// 유일한 경로. Awake와 ResetGame에서만 부른다.</summary>
    private void ResetInventory()
    {
        inventorySlots.Clear();
        GrowInventoryToCapacity();
        SelectedSlotIndex = 0;
        IsWeaponSelected = false;

        int startingMines = config != null ? config.debugStartingMineCount : 2;
        int startingBombs = config != null ? config.debugStartingBombCount : 1;
        for (int i = 0; i < startingMines; i++) TryAddMine();
        for (int i = 0; i < startingBombs; i++) TryAddBomb();
    }

    private int gameSessionSeed;
    private bool gameSessionSeedInitialized;

    /// <summary>같은 사이클(오늘) 안에서는 VillageScene을 몇 번을 다시 들어가도 같은 시드를 돌려줘서
    /// 똑같은 맵이 나오게 한다. ResetDay()로 사이클이 넘어가면 자동으로 다른 값이 나온다.
    /// (Random.Range(int.MinValue, int.MaxValue)는 내부 범위 계산에서 오버플로가 나는지
    /// 항상 같은 값을 반환해서 시드가 안 바뀌는 버그가 있었다 - Guid 기반으로 교체.)</summary>
    public int GetVillageMapSeedForToday()
    {
        if (!gameSessionSeedInitialized)
        {
            gameSessionSeedInitialized = true;
            gameSessionSeed = System.Guid.NewGuid().GetHashCode();
        }
        return gameSessionSeed + CycleCount * 7919;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        Health = MaxHealth;
        ResetInventory();
        // 구간 알림 자막. 씬 파일을 바꾸지 않으려고 살아남는 GameManager 오브젝트에 붙인다.
        gameObject.AddComponent<VillagePhaseNotice>();
        // 구간별 추가 몬스터 소환. 마을에서만 동작하고 목록이 비어 있으면 아무것도 하지 않는다.
        villageSpawner = gameObject.AddComponent<VillageMonsterSpawner>();
        // 트럭 씬 조명을 마을 시간(해질녘 진행도)에 맞춰 어둡게 한다. 트럭 씬에서만 동작한다.
        gameObject.AddComponent<TruckNightLighting>();
        SceneManager.sceneLoaded += ClearFieldRecordsAfterNewGameSceneLoad;
    }

    private void OnDestroy()
    {
        if (Instance == this) SceneManager.sceneLoaded -= ClearFieldRecordsAfterNewGameSceneLoad;
    }

    // 새 게임(ResetGame) 뒤 첫 씬이 다 불러와진 때. 마을에서 바로 새 게임을 시작하면(체력 0 → [다시 시작]) ResetGame이 기록을 비운 "다음"에
    // 마을이 내려가며 동물(AnimalRescue.OnDestroy)과 줍지 않은 시체(MonsterCorpsePickup.OnDestroy)가 옛 맵 자리를 다시 저장한다 - 그대로 두면
    // 새 게임 첫 맵에서 같은 Id의 동물·몬스터가 옛 좌표(새 맵에선 바닥 밖일 수 있음)로 복원된다. 그래서 언로드가 끝난 이 시점에 한 번 더 비운다.
    // 날이 바뀌거나(ResetDay) 마을과 트럭을 오가는 평소 진행은 이 표시를 켜지 않으므로 저장·복원이 그대로다.
    private void ClearFieldRecordsAfterNewGameSceneLoad(Scene scene, LoadSceneMode mode)
    {
        if (!clearFieldRecordsOnNextSceneLoad) return;
        clearFieldRecordsOnNextSceneLoad = false;
        animalFieldStates.Clear();
        monsterCorpsePositions.Clear();
    }
}
