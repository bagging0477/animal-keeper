using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 게임 전체의 밸런스 수치를 한곳에 모아둔 ScriptableObject. 코드를 건드리지 않고
/// Inspector에서 이 에셋(Assets/Settings/GameBalanceConfig.asset)의 값만 바꾸면
/// 몬스터/플레이어/정산/무기/상점 밸런스가 즉시 반영된다.
/// </summary>
[CreateAssetMenu(fileName = "GameBalanceConfig", menuName = "Animal Keeper/Game Balance Config")]
public class GameBalanceConfig : ScriptableObject
{
    [Header("몬스터 - 데미지")]
    [Tooltip("순찰형 몬스터(MonsterAI)가 플레이어를 붙잡았을 때 주는 데미지(%)")]
    public int patrolMonsterDamage = 47;

    [Tooltip("소리반응형 몬스터(SoundReactiveMonsterAI)가 플레이어를 붙잡았을 때 주는 데미지(%)")]
    public int soundReactiveMonsterDamage = 47;

    [Header("몬스터 - 체력")]
    [Tooltip("모든 몬스터(MonsterHealth)의 최대 체력. 정수가 아니어도 되며 실제 체력은 반올림해서 적용된다.")]
    public float monsterMaxHealth = 4.5f;

    [Header("몬스터 - 감지")]
    [Tooltip("순찰형 몬스터가 플레이어를 발견하는 거리")]
    public float patrolMonsterDetectRange = 4.05f;

    [Tooltip("순찰형 몬스터(늑대)가 이 거리보다 멀어지면 즉시 추격을 멈추고 그 자리에서 잠시 수색한 뒤 순찰로 돌아간다. " +
        "추격 속도(monsterChaseSpeed)가 트래퍼/거너 걷기 속도보다 빠르므로, 스프린트로 떼어낼 수 있는 거리여야 한다 " +
        "(DetectRange보다는 커야 바로 재발견되지 않는다).")]
    public float patrolMonsterLoseRange = 5.5f;

    [Tooltip("소리반응형 몬스터가 플레이어를 발견하는 거리")]
    public float soundReactiveMonsterDetectRange = 2.03f;

    [Tooltip("소리반응형 몬스터가 추격을 포기하기 시작하는(수색 상태로 전환되는) 거리. 기존(9)보다 1.5배 늘려서 " +
        "시야를 놓쳐도 더 멀리까지 쫓아오게 한다.")]
    public float soundReactiveMonsterLoseRange = 13.5f;

    [Tooltip("소리반응형 몬스터가 동물 소리를 듣고 반응하는 거리")]
    public float soundReactiveMonsterHearRange = 15f;

    [Header("몬스터 - 늑대(순찰형) 전용: 영역과 추격 피로")]
    [Tooltip("늑대의 영역 반경. 스폰 위치(홈)에서 플레이어까지의 거리가 이 값을 넘으면 추격을 포기하고 홈으로 걸어 돌아간다. " +
        "영역 밖에 있는 플레이어는 새로 발견하지도 않는다. 방 하나가 약 20칸이고, 너무 작으면 홈에서 바깥쪽으로 1~2초만 달려도 포기해 버린다.")]
    public float wolfLeashRadius = 14f;

    [Tooltip("늑대가 전속력(monsterChaseSpeed)으로 이 시간(초) 동안 계속 추격하면 잠깐 숨을 고른다.")]
    public float wolfChaseBurstDuration = 3.5f;

    [Tooltip("숨을 고르는 시간(초). 이 동안은 추격 속도가 wolfWindedSpeedMultiplier배로 떨어진다.")]
    public float wolfWindedDuration = 1.5f;

    [Tooltip("숨을 고르는 동안의 추격 속도 배율(monsterChaseSpeed 기준).")]
    [Range(0.1f, 1f)] public float wolfWindedSpeedMultiplier = 0.5f;

    [Header("몬스터 - 탐색(Searching) 상태")]
    [Tooltip("추격을 포기한 순찰형 몬스터가 마지막 목격 위치에 도착한 뒤 두리번거리는 시간(초)의 최솟값. " +
        "실제 시간은 최솟값~최댓값 사이에서 매번 랜덤으로 정해지고, 끝나면 순찰로 돌아간다. 소리반응형 몬스터도 같은 값으로 탐색하고, 끝나면 배회로 돌아간다.")]
    public float monsterSearchLookDurationMin = 2f;

    [Tooltip("두리번거리는 시간(초)의 최댓값 - 위 최솟값과 함께 랜덤 범위를 정한다.")]
    public float monsterSearchLookDurationMax = 3f;

    [Tooltip("두리번거리는 동안 좌우로 고개(바라보는 방향)를 바꾸는 간격(초). 작을수록 빠르고 초조하게 두리번거린다.")]
    public float monsterSearchLookTurnInterval = 0.6f;

    [Tooltip("마지막 목격 위치까지 이 시간(초) 안에 도착하지 못하면(길이 막혔거나 너무 멀면) 그 자리에서 바로 두리번거리기 시작한다.")]
    public float monsterSearchTravelTimeout = 5f;

    [Tooltip("두리번거리는 도중 방향을 바꿀 차례마다 제자리에서 돌아보는 대신 주변으로 몇 걸음 옮길 확률(0~1). 0이면 제자리에서만 두리번거린다.")]
    [Range(0f, 1f)]
    public float monsterSearchStepChance = 0.4f;

    [Tooltip("두리번거리며 몇 걸음 옮길 때, 탐색 도착 지점에서 최대 이 거리 안쪽으로만 움직인다.")]
    public float monsterSearchStepRadius = 0.8f;

    [Tooltip("두리번거리며 몇 걸음 옮길 때의 이동속도 - 순찰 속도보다 느리게 둬서 조심스럽게 살피는 느낌을 낸다.")]
    public float monsterSearchStepSpeed = 1.2f;

    [Header("몬스터 - 포획 판정")]
    [Tooltip("순찰형 몬스터가 이 거리 안으로 들어오면 플레이어를 붙잡은 것으로 판정한다")]
    public float patrolMonsterCatchRange = 0.7f;

    [Tooltip("소리반응형 몬스터가 이 거리 안으로 들어오면 플레이어를 붙잡은 것으로 판정한다")]
    public float soundReactiveMonsterCatchRange = 0.7f;

    [Tooltip("순찰형(늑대)이 접촉 범위(patrolMonsterCatchRange) 안에 있는 동안 공격하는 간격(초). 처음 닿으면 바로 한 번, 그 뒤 범위 안에 있으면 이 간격마다 " +
        "다시 피해를 준다. 범위를 잠깐 벗어났다 들어와도 간격은 처음부터 다시 세지 않는다(가만히 있든 조금씩 움직이든 맞는 간격이 같다).")]
    [Min(0.05f)]
    public float patrolMonsterAttackInterval = 1.5f;

    [Tooltip("소리반응형이 접촉 범위(soundReactiveMonsterCatchRange) 안에 있는 동안 공격하는 간격(초). 규칙은 patrolMonsterAttackInterval과 같다.")]
    [Min(0.05f)]
    public float soundReactiveMonsterAttackInterval = 1.5f;

    [Tooltip("늑대·소리반응형이 추격하다 플레이어 가까이 오면 멈추는 거리 = 각자의 접촉 범위 x 이 비율. 1보다 작아 접촉 범위 안쪽이지만 플레이어 위에 겹쳐 앉지는 않는다.")]
    [Range(0.1f, 0.95f)]
    public float monsterContactStopRatio = 0.6f;

    [Tooltip("몬스터가 목적지(순찰 웨이포인트/배회 지점 등)에 도착했다고 판정하는 거리 - 두 몬스터 타입이 공통으로 쓴다")]
    public float monsterWaypointStopDistance = 0.2f;

    [Header("몬스터 - 추격 포기 / 반응성")]
    [Tooltip("Chase 중 플레이어와의 거리가 위의 LoseRange를 넘거나(벽/장애물에 가려 Linecast가 막혀도 같은 취급) " +
        "완전히 시야를 놓친 상태가 이 시간(초) 이상 '연속으로' 유지되어야 추격을 포기하고 Search로 전환한다. " +
        "한순간 스치듯 놓친 것만으로는 포기하지 않아서, 코너 뒤로 잠깐 숨었다가 다시 보이면 계속 쫓아온다.")]
    public float chaseGiveUpSightLostDuration = 2f;

    [Tooltip("Chase 중 몬스터가 플레이어의 최신 위치로 목적지(SetDestination)를 다시 잡는 주기(초). " +
        "0보다 크게 두면 플레이어가 급하게 코너를 꺾었을 때 몬스터가 살짝 늦게 반응하는 느낌을 준다 - 매 프레임 완벽하게 추적하지 않는다.")]
    public float chaseDirectionUpdateInterval = 0.25f;

    [Tooltip("소리반응형 몬스터(SoundReactiveMonsterAI) 전용 추격 포기 시간(초). 위 chaseGiveUpSightLostDuration은 " +
        "순찰형(MonsterAI)과 공유하는 값이라 그대로 늘리면 순찰형까지 같이 바뀌므로, blood 몬스터만 따로 더 오래 " +
        "쫓아오게 하려고 분리했다 - 순찰형은 이 필드와 무관하게 항상 chaseGiveUpSightLostDuration을 그대로 쓴다.")]
    public float soundReactiveMonsterChaseGiveUpDuration = 3.5f;

    [Tooltip("소리반응형 몬스터(SoundReactiveMonsterAI) 전용 최대 추격 지속 시간(초). 시야가 계속 확보돼도 추격이 이 시간을 " +
        "넘기면 추격을 끝내고 마지막 목격 위치로 가서 탐색(Search)한다. 0이면 무제한 - 시야를 놓쳐야만 포기한다.")]
    public float soundReactiveMonsterMaxChaseDuration = 10f;

    [Header("몬스터 - 소리 강도 (Blood 몬스터 전용: 감지 범위와 Investigate 접근 거리 모두 이 값에 비례한다)")]
    [Tooltip("소리 내는 동물(AnimalSoundFlee)이 내는 소리의 강도. 기준값 1.0 - 감지 범위/접근 거리를 그대로(배율 1) 적용한다.")]
    public float animalSoundIntensity = 1f;

    [Tooltip("플레이어가 스프린트 중 주기적으로 내는 발소리의 강도. 동물 소리(1.0)보다 약해서, 감지 범위와 " +
        "한 번에 다가오는 접근 거리 모두 이 비율만큼 줄어든다(예: 0.3이면 감지 범위 30%, 접근 거리도 30%).")]
    public float sprintSoundIntensity = 0.3f;

    [Tooltip("플레이어가 스프린트 중일 때 이 주기(초)마다 발소리 SoundEvent를 하나씩 발생시킨다.")]
    public float sprintSoundInterval = 0.5f;

    [Tooltip("들리는 발소리(AudioManager.PlayFootstep) 한 걸음의 거리(칸). 실제로 움직인 거리만큼 세어 이 거리마다 한 번 소리를 내므로, " +
        "걷기(playerMoveSpeed 3.75칸/초 → 약 0.43초)·달리기(스프린트 배율만큼 빠름 → 약 0.33~0.36초) 간격이 속도에 맞춰 바뀐다. " +
        "몬스터가 듣는 소리(sprintSoundInterval의 SoundEvents)와는 따로다.")]
    [Min(0.1f)] public float footstepStrideLength = 1.6f;

    [Tooltip("소리를 들은 소리반응형 몬스터가 Investigate 상태에서 한 번에 소리 발생 지점 쪽으로 좁히는 거리 " +
        "비율(0~1, 소리 강도 1.0 기준). 실제 적용 비율은 여기에 그 소리의 강도를 곱한 값이라, 강도가 낮을수록 " +
        "(예: 스프린트 발소리) 한 걸음에 다가가는 거리도 그만큼 작아진다. 소리가 반복되면(동물이 계속 울거나 " +
        "플레이어가 계속 스프린트하면) 매번 이만큼씩 더 다가가는 식으로 누적된다.")]
    [Range(0f, 1f)]
    public float soundInvestigateApproachFraction = 0.35f;

    [Tooltip("동물을 주울 때(AnimalRescue) 한 번 내는 소리 이벤트의 강도. 줍기 효과음 재생 여부와 상관없이 낸다.")]
    public float animalPickupSoundIntensity = 0.6f;

    [Tooltip("도망치는 동물(AnimalFlee와 그 하위)이 도주하는 동안 내는 소리 이벤트의 강도. 도주 시작 때 한 번, 그 뒤 animalFleeSoundInterval마다 낸다. " +
        "도주 시작 때 이미 울음/날갯짓 소리 이벤트(animalSoundIntensity)를 내는 레서판다·거위는 시작 때 이 이벤트를 따로 내지 않는다.")]
    public float animalFleeSoundIntensity = 0.6f;

    [Tooltip("도망치는 동물이 도주하는 동안 소리 이벤트를 반복해서 내는 주기(초).")]
    public float animalFleeSoundInterval = 0.5f;

    [Header("바닥 타일 변형 (VillageScene 절차적 생성 전용)")]
    [Tooltip("Perlin Noise 샘플링 좌표에 곱해지는 배율. 값이 작을수록 노이즈가 넓게 퍼져서 " +
        "변형 타일 패치(이끼/얼룩)가 더 크고 완만하게 뭉친다. 값이 크면 패치가 잘게 쪼개져 " +
        "지저분해 보이므로 0.1~0.2 정도의 작은 값을 권장한다.")]
    public float floorPatchNoiseScale = 0.15f;

    [Tooltip("이 값 이상인 노이즈 영역에만 변형 타일이 나타난다(0~1). 값이 클수록 패치 빈도가 " +
        "줄어든다. 타일마다 독립적으로 확률 판정하는 대신 이 임계값으로 넓은 노이즈 지형 중 " +
        "일부 봉우리만 잘라내므로, 패치가 소금 뿌린 것처럼 흩어지지 않고 뭉쳐서 나타난다.")]
    [Range(0f, 1f)]
    public float floorPatchThreshold = 0.62f;

    [Header("몬스터 - 시체 획득 (임시값)")]
    [Tooltip("늑대 기반 순찰형 몬스터(PatrolMonster) 처치 후 시체를 주웠을 때의 무게. 일반 동물(1~10)보다 " +
        "더 무겁게 잡은 임시값이며, 최종 밸런스는 나중에 조정한다. 소리반응형(Blood) 몬스터에는 적용되지 않는다.")]
    public int wolfCorpseWeight = 15;

    [Header("몬스터 - 스폰 (VillageScene 절차적 생성 전용)")]
    [Tooltip("몬스터가 스폰될 때 플레이어 스폰 위치로부터 최소 이 거리 이상 떨어진 곳에만 생성되도록 시도한다. " +
        "스폰 시점에만 적용되며, 스폰 이후 순찰/배회로 이 범위 안에 들어오는 것은 막지 않는다.")]
    public float monsterMinSpawnDistanceFromPlayer = 6f;

    [Tooltip("맵 생성 몬스터 중 늑대(MonsterAI) 비율. 격자 배치는 날짜별 표(dayMonsterPlans)가 비어 있을 때만 쓴다. 새 종류(호저·코뿔소·박쥐 등 MonsterSpawnPool)가 허용되는 배치에서만 쓴다 - 새 종류 확률을 뺀 나머지를 " +
        "늑대와 소리반응형이 이 값과 soundReactiveMonsterSpawnShare의 비로 나눈다. 새 종류가 하나도 허용되지 않는 배치(한 줄 배치)는 예전처럼 균등하게 뽑는다.")]
    [Range(0f, 1f)]
    public float patrolMonsterSpawnShare = 0.35f;

    [Tooltip("맵 생성 몬스터 중 소리반응형(SoundReactiveMonsterAI) 비율. patrolMonsterSpawnShare 설명 참고.")]
    [Range(0f, 1f)]
    public float soundReactiveMonsterSpawnShare = 0.2f;

    [Header("격자 맵 길 (VillageScene 격자 배치 전용)")]
    [Tooltip("방과 방을 잇는 길의 폭(칸). 방의 변마다 이 폭의 차선(입구 안쪽 2칸까지 장애물 없음)이 있어야 그 변으로 이웃과 이어진다. " +
        "기본 6, 7은 시험용(Forest 남/북, Graveyard 북 입구가 7칸까지 열려 있다).")]
    [Range(3, 8)]
    public int gridCorridorWidth = 6;

    [Tooltip("격자 칸 사이 틈(칸). 길이 이 틈 안에서 꺾이므로 길 폭 + 2 이상이어야 한다 - 더 좁으면 그 맵은 폭 + 2로 넓혀 만들고 경고를 남긴다.")]
    [Min(0)]
    public int gridCorridorGap = 8;

    [Tooltip("길 가장자리에서 안쪽으로 몇 칸에 걸쳐 어두워질지(방 가장자리의 VillageMapGenerator.outsideMaskInnerFadeWidth와 같은 방식). " +
        "1이면 폭 6 길의 가운데 4칸은 방 가운데와 같은 밝기로 남는다. 0이면 길 가장자리에서 바로 끊긴다.")]
    [Range(0f, 4f)]
    public float gridCorridorFadeDepth = 1f;

    [Header("격자 맵 스폰 (VillageScene 격자 배치 전용 - 한 줄 배치는 VillageMapGenerator의 방당 고정 수를 쓴다)")]
    [Tooltip("격자 맵 전체 동물 수. 대상 방마다 먼저 한 마리씩 돌아가고, 남으면 방당 상한까지 바닥이 넓은 방에 더 자주 간다. " +
        "모든 방이 상한에 차서 다 못 놓으면 경고를 남기고 상한까지만 놓는다.")]
    [Min(0)]
    public int gridAnimalTotal = 41;

    [Tooltip("격자 맵 전체 몬스터 수 - 날짜별 표(dayMonsterPlans)가 비어 있을 때만 쓴다. 표가 있으면 그날 mapMonsters 합계가 총량이다. " +
        "트럭 방(과 VillageMapGenerator.monsterFreeRoomRadius 안의 방)에는 두지 않고, 나머지 방에 동물과 같은 규칙으로 나눈다.")]
    [Min(0)]
    public int gridMonsterTotal = 18;

    [Tooltip("격자 맵에서 방 하나에 둘 수 있는 동물 최대 수")]
    [Min(1)]
    public int gridMaxAnimalsPerRoom = 6;

    [Tooltip("격자 맵에서 방 하나에 둘 수 있는 몬스터 최대 수")]
    [Min(1)]
    public int gridMaxMonstersPerRoom = 4;

    [Header("상태이상 - 포획망 스턴 / 마취총 수면")]
    [Tooltip("포획망에 맞은 몬스터가 스턴 상태가 되는 시간(초)")]
    public float stunDuration = 0.4f;

    [Tooltip("마취총에 맞은 뒤 실제로 잠들기까지 걸리는 시간(초)")]
    public float sleepDelay = 1f;

    [Tooltip("잠든 상태가 유지되는 시간(초) - 몬스터와 동물 모두에게 적용. 마취총은 거너만 쏠 수 있어 사실상 거너 전용 수치다.")]
    public float sleepDuration = 4.2f;

    [Header("플레이어")]
    [Tooltip("플레이어 최대 체력(%)")]
    public int playerMaxHealth = 100;

    [Header("플레이어 시야 (VillageScene 전용)")]
    [Tooltip("항상 켜져 있는 기본 원형 시야(Ambient Vision)의 반경")]
    public float ambientVisionRadius = 3f;

    [Tooltip("체크하면 기본 원형 시야(Ambient Vision) 범위 안은 벽/장애물 그림자를 무시하고 항상 전부 보인다. " +
        "바로 옆에 있는데 벽 때문에 시야가 뚝 끊겨 보이는 이질감을 없애기 위한 옵션 - 부채꼴 시야(Focused Vision)는 " +
        "이 옵션과 무관하게 항상 벽에 가려진다(스텔스의 핵심이라 그대로 둔다).")]
    public bool ambientVisionIgnoresShadows = true;

    [Tooltip("바라보는 방향으로 밝혀지는 부채꼴 시야(Focused Vision)의 반경")]
    public float focusedVisionRadius = 13f;

    [Tooltip("부채꼴 시야(Focused Vision)의 각도(도)")]
    public float focusedVisionAngle = 80f;

    [Tooltip("부채꼴 시야가 벽/장애물에 가려질 때 그림자 경계를 얼마나 부드럽게 처리할지 (0 = 칼같이 딱 끊김, 1 = 최대한 부드럽게). " +
        "너무 딱딱하게 끊기면 이질감이 들어서 기본값을 약간 부드럽게 뒀다.")]
    [Range(0f, 1f)]
    public float focusedVisionShadowSoftness = 0.5f;

    [Header("시야 라이트 블렌딩 - 원형/부채꼴 시야가 겹치는 경계가 띠처럼 보이지 않게")]
    [Tooltip("원형/부채꼴 시야 라이트 공통 밝기(Light2D Intensity). 둘을 같게 둬야 겹치는 곳에서 밝기가 어긋나지 않는다. " +
        "1을 넘기면 화면 최대 밝기에서 잘려 평평한 띠가 생기고 그 가장자리가 오히려 날카롭게 보인다.")]
    public float visionLightIntensity = 1f;

    [Tooltip("원형/부채꼴 시야 라이트 공통 감쇠 곡선 세기(Light2D Falloff Strength). 둘을 같은 곡선으로 어두워지게 한다.")]
    [Range(0f, 1f)]
    public float visionLightFalloffStrength = 0.5f;

    [Tooltip("부채꼴 시야 양옆 가장자리에서 한쪽당 몇 도에 걸쳐 서서히 어두워질지. 클수록 원형 시야와 부드럽게 섞인다 " +
        "(부채꼴 각도의 절반을 넘으면 가운데부터 바로 어두워지기 시작한다).")]
    public float focusedVisionEdgeFadeAngle = 30f;

    [Tooltip("부채꼴 시야가 최대 밝기를 유지하는 거리(반경 대비 비율). 작을수록 플레이어에서 멀어지며 일찍부터 서서히 어두워진다.")]
    [Range(0f, 1f)]
    public float focusedVisionInnerRadiusRatio = 0.55f;

    [Header("시야 라이트 색 (빛 효과 규칙 - Logs/Lighting/lighting_proposal.md)")]
    [Tooltip("원형 기본 시야(Ambient Vision)와 트럭 주변 시야 라이트 색 - 차가운 흰색. 밝기는 visionLightIntensity 그대로.")]
    public Color ambientVisionLightColor = new Color(0.86f, 0.92f, 1f, 1f);

    [Tooltip("부채꼴 손전등 시야(Focused Vision) 라이트 색 - 따뜻한 흰색. 밝기는 visionLightIntensity 그대로.")]
    public Color focusedVisionLightColor = new Color(1f, 0.87f, 0.66f, 1f);

    [Header("트럭 주변 시야 (VillageScene)")]
    [Tooltip("트럭 가운데를 중심으로 늘 밝게 보이는 원형 시야 반경(칸). 0이면 끈다. 원형 기본 시야와 같은 밝기·감쇠·색이고 벽·장애물 그림자는 쓰지 않는다(트럭 자신이 막지 않게). " +
        "시야 판정(PlayerVision.IsVisibleToPlayer - 몬스터 눈 발광, 시간 소환 위치)에 들어가지만, 박쥐가 멈추는 정면 손전등 시야(IsInFocusedVision)에는 들어가지 않는다.")]
    [Min(0f)] public float truckVisionRadius = 5f;

    [Header("트럭 씬 밤 조명 (TruckScene - 마을 시간에 따라 점점 어두워짐, TruckNightLighting)")]
    [Tooltip("체크하면 트럭 씬 조명이 마을 해질녘 진행도(GetSteppedDuskProgress, 0초 → duskDurationSeconds)를 따라 씬에 저장된 낮 값에서 아래 밤 값으로 바뀐다. " +
        "끄면 씬에 저장된 조명 그대로다.")]
    public bool truckNightLightingEnabled = true;
    [Tooltip("밤(해질녘 끝)일 때 트럭 전체 조명(RVGlobalLight) 세기. 씬 값은 0.85. 실내 물건·수의사가 잘 보이게 너무 낮추지 않는다.")]
    [Range(0f, 2f)] public float truckNightGlobalIntensity = 0.5f;
    [Tooltip("밤일 때 트럭 전체 조명 색 - 푸른 밤빛. 씬 값은 따뜻한 낮빛(1, 0.94, 0.84).")]
    public Color truckNightGlobalColor = new Color(0.66f, 0.72f, 1f, 1f);
    [Tooltip("밤일 때 천장 등(CeilingLight) 세기. 씬 값은 0.3 - 밤에는 실내등이 더 밝게 보이도록 올린다(색은 씬 값 그대로).")]
    [Range(0f, 2f)] public float truckNightCeilingIntensity = 0.7f;

    [Header("마을 해질녘 (VillageScene - 마을 시간에 따라 점점 어두워짐, PlayerVision)")]
    [Tooltip("마을 시간 0초부터 이 시간(초)까지 원형 기본 시야가 해질녘 값에서 밤 값(ambientVisionRadius x 클래스 배율)으로 줄어든다. " +
        "이 시간 뒤로는 지금 밤 그대로다. 0이면 해질녘 없이 처음부터 밤.")]
    [Min(0f)] public float duskDurationSeconds = 120f;

    [Tooltip("마을 시간 0초의 원형 기본 시야 반경(칸). 화면(세로 반 5.6칸, 16:9 대각 반 약 11.4칸)을 다 덮을 만큼 크게 잡는다. " +
        "전체 조명(Global Light)은 계속 0이라 밝은 곳은 이 원 안뿐이다 - 그래서 시야 판정(IsVisibleToPlayer)이 화면과 그대로 같다. " +
        "밤 반경보다 작으면 밤 반경을 쓴다.")]
    [Min(0f)] public float duskStartAmbientVisionRadius = 14f;

    [Tooltip("마을 시간 0초의 원형 기본 시야 밝기(Light2D 세기). 해질녘이 끝나면 visionLightIntensity로 맞춰진다. 손전등·트럭 시야 밝기는 바뀌지 않는다.")]
    [Min(0f)] public float duskStartLightIntensity = 1f;

    [Tooltip("마을 시간 0초에 원형 기본 시야 안쪽(감쇠 없이 고르게 밝은 부분)이 반경에서 차지하는 비율. 크면 화면 가장자리까지 고르게 밝다. " +
        "해질녘이 끝나면 씬에 넣어 둔 안쪽 반경(0)으로 돌아간다. 화면 밝기만 바꾸고 시야 판정(바깥 반경 기준)에는 영향이 없다.")]
    [Range(0f, 0.95f)] public float duskStartInnerRadiusRatio = 0.7f;

    [Header("마을 해질녘 색 (노을 → 황혼 → 밤 - 원형 시야 빛 색 x 화면 전체에 더하는 색)")]
    [Tooltip("황혼 색이 가장 진한 시각(초). 0초 노을 → 이 시각 황혼 → duskDurationSeconds 밤 색. duskDurationSeconds보다 작아야 한다.")]
    [Min(0f)] public float duskTwilightSeconds = 60f;

    [Tooltip("0초 원형 기본 시야 빛 색(세기 '강' 기준) - 따뜻한 주황 노을. 빛 색은 바닥·동물·몬스터·플레이어 그림에 곱해지므로 빛이 닿은 곳만 물든다. " +
        "실제 색 = 밤 빛 색(ambientVisionLightColor)에서 이 색 쪽으로 세기만큼 간 색. 트럭·손전등 빛 색은 바뀌지 않는다.")]
    public Color duskSunsetLightColor = new Color(1f, 0.55f, 0.38f, 1f);

    [Tooltip("황혼(duskTwilightSeconds) 원형 기본 시야 빛 색(세기 '강' 기준) - 분홍빛 도는 보라.")]
    public Color duskTwilightLightColor = new Color(0.88f, 0.46f, 0.86f, 1f);

    [Tooltip("0초에 화면 전체에 더하는 색(세기 '강' 기준, VillageNightTint) - 노을 하늘빛. 보이는 곳·안 보이는 곳에 똑같이 더해 시야 밖이 드러나지 않는다. " +
        "실제 색 = 해질녘 끝 구간의 어둠 색에서 이 색 쪽으로 세기만큼 간 색. 해질녘 동안은 구간별 어둠 색 대신 이 색을 쓴다.")]
    public Color duskSunsetTintColor = new Color(0.28f, 0.1f, 0f, 1f);

    [Tooltip("황혼(duskTwilightSeconds)에 화면 전체에 더하는 색(세기 '강' 기준) - 보라 하늘빛.")]
    public Color duskTwilightTintColor = new Color(0.12f, 0.02f, 0.15f, 1f);

    public enum DuskColorStrength { Weak, Medium, Strong }

    [Tooltip("노을·황혼 색 세기 단계(약·중·강). 단계별 값은 아래 세 값.")]
    public DuskColorStrength duskColorStrength = DuskColorStrength.Weak;

    [Tooltip("세기 '약': 밤 색에서 노을·황혼 색 쪽으로 가는 비율(0 = 밤 색 그대로, 1 = 위에 넣은 색 그대로).")]
    [Range(0f, 1f)] public float duskColorStrengthWeak = 0.5f;
    [Tooltip("세기 '중' 비율.")]
    [Range(0f, 1f)] public float duskColorStrengthMedium = 0.8f;
    [Tooltip("세기 '강' 비율.")]
    [Range(0f, 1f)] public float duskColorStrengthStrong = 1f;

    /// <summary>지금 세기 단계의 비율(0~1).</summary>
    public float DuskColorStrengthValue => duskColorStrength switch
    {
        DuskColorStrength.Weak => duskColorStrengthWeak,
        DuskColorStrength.Strong => duskColorStrengthStrong,
        _ => duskColorStrengthMedium,
    };

    /// <summary>진행도를 몇 단계로 끊는지. 원형 시야 라이트와 화면 어둠 색이 같은 단계로 바뀐다(120초면 0.2초에 한 번).</summary>
    public const int DuskProgressSteps = 600;

    /// <summary>해질녘 진행도: 마을 시간 0초 = 0(해질녘 시작), duskDurationSeconds 이상 = 1(밤). 해질녘을 껐으면(0초) 항상 1.</summary>
    public float GetDuskProgress(float villageSeconds) =>
        duskDurationSeconds <= 0f ? 1f : Mathf.Clamp01(villageSeconds / duskDurationSeconds);

    /// <summary>GetDuskProgress를 DuskProgressSteps 단위로 끊은 값. 밤(1)은 끊지 않는다.</summary>
    public float GetSteppedDuskProgress(float villageSeconds)
    {
        float p = GetDuskProgress(villageSeconds);
        return p >= 1f ? 1f : Mathf.Floor(p * DuskProgressSteps) / DuskProgressSteps;
    }

    // 0 노을 → k 황혼 → 1 밤. 노을·황혼 색은 밤 색에서 세기만큼 간 색. 진행도 1이면 정확히 밤 색.
    private Color DuskKeyed(float progress, Color sunset, Color twilight, Color night)
    {
        if (progress >= 1f) return night;
        float s = DuskColorStrengthValue;
        Color a = Color.Lerp(night, sunset, s), b = Color.Lerp(night, twilight, s);
        float k = duskDurationSeconds > 0f ? Mathf.Clamp(duskTwilightSeconds / duskDurationSeconds, 0f, 0.999f) : 0f;
        progress = Mathf.Clamp01(progress);
        Color c = progress <= k && k > 0f ? Color.Lerp(a, b, progress / k) : Color.Lerp(b, night, (progress - k) / (1f - k));
        c.a = 1f;
        return c;
    }

    /// <summary>진행도 progress에서의 원형 기본 시야 빛 색. 1이면 정확히 ambientVisionLightColor.</summary>
    public Color GetDuskAmbientLightColor(float progress) =>
        DuskKeyed(progress, duskSunsetLightColor, duskTwilightLightColor, ambientVisionLightColor);

    /// <summary>진행도 progress에서 화면 전체에 더하는 색. 해질녘 동안은 노을·황혼 색에서 해질녘 끝 구간의 어둠 색으로 가고, 1이면 phase 구간의 어둠 색 그대로.</summary>
    public Color GetDuskDarknessColor(float progress, int phase)
    {
        if (progress >= 1f) return GetVillagePhaseDarknessColor(phase);
        Color end = GetVillagePhaseDarknessColor(GameManager.ComputeVillagePhase(duskDurationSeconds, this));
        return DuskKeyed(progress, duskSunsetTintColor, duskTwilightTintColor, end);
    }

    /// <summary>진행도 progress(0~1)에서의 원형 기본 시야 반경. nightRadius는 밤 반경(클래스 배율 적용). 1이면 정확히 nightRadius.</summary>
    public float GetDuskAmbientVisionRadius(float nightRadius, float progress) =>
        progress >= 1f ? nightRadius : Mathf.Lerp(Mathf.Max(duskStartAmbientVisionRadius, nightRadius), nightRadius, Mathf.Clamp01(progress));

    [Header("마을 어둠 색 (구간별 - 화면 전체에 같은 색을 더한다, VillageNightTint)")]
    [Tooltip("1~5구간에 화면 전체에 더하는 색. 해질녘(duskDurationSeconds) 동안은 위 해질녘 색을 쓰고, 그 뒤 이 색을 따른다. 해질녘 보라 → 밤 남색 → 깊은 밤 → 새벽 전(가장 어두움) → 5구간 붉은 경고. " +
        "보이는 곳·안 보이는 곳에 똑같이 더하므로 시야 밖 몬스터가 드러나지 않는다. 비어 있거나 모자라면 마지막 색을 쓰고, 없으면 검정(더하지 않음).")]
    public Color[] villagePhaseDarknessColors =
    {
        new Color32(0x0A, 0x08, 0x10, 0xFF),
        new Color32(0x05, 0x08, 0x12, 0xFF),
        new Color32(0x03, 0x05, 0x0C, 0xFF),
        new Color32(0x02, 0x03, 0x06, 0xFF),
        new Color32(0x0C, 0x03, 0x06, 0xFF),
    };

    /// <summary>phase(1~5) 구간의 어둠 색. 목록이 모자라면 마지막 색, 비어 있으면 검정.</summary>
    public Color GetVillagePhaseDarknessColor(int phase)
    {
        if (villagePhaseDarknessColors == null || villagePhaseDarknessColors.Length == 0) return Color.black;
        return villagePhaseDarknessColors[Mathf.Clamp(phase - 1, 0, villagePhaseDarknessColors.Length - 1)];
    }

    [Header("클래스 - 시야 범위 배율 (기준치 대비, %) - 100이면 기준치(위 ambientVisionRadius 등) 그대로. " +
        "원형 시야(Ambient)와 부채꼴 시야(Focused)를 따로 조절할 수 있다.")]
    [Tooltip("스카우트 기본 원형 시야(Ambient Vision) 반경 배율.")]
    public int scoutAmbientVisionRangePercent = 100;

    [Tooltip("트래퍼 기본 원형 시야(Ambient Vision) 반경 배율.")]
    public int trapperAmbientVisionRangePercent = 100;

    [Tooltip("거너 기본 원형 시야(Ambient Vision) 반경 배율 - 부채꼴 시야보다도 더 넓게 잡아서, " +
        "바로 근처에서도 다른 클래스보다 확실히 더 잘 보이게 한다.")]
    public int gunnerAmbientVisionRangePercent = 150;

    [Tooltip("스카우트 부채꼴 시야(Focused Vision)의 반경/각도 배율.")]
    public int scoutFocusedVisionRangePercent = 100;

    [Tooltip("트래퍼 부채꼴 시야(Focused Vision)의 반경/각도 배율.")]
    public int trapperFocusedVisionRangePercent = 100;

    [Tooltip("거너 부채꼴 시야(Focused Vision)의 반경/각도 배율 - " +
        "체력이 낮은 대신 더 멀리, 더 넓게 보고 안전한 거리에서 대응할 수 있는 컨셉.")]
    public int gunnerFocusedVisionRangePercent = 125;

    [Header("플래시라이트 패시브 - 사기 전 부채꼴 시야 크기 (원형 시야에는 영향 없음)")]
    [Tooltip("플래시라이트 패시브가 없을 때 부채꼴 시야 반경(안쪽/바깥 모두)에 곱하는 배율. 클래스 배율 뒤에 곱한다 " +
        "(최종 = focusedVisionRadius x 클래스 배율 x 이 값). 사면 1(지금 크기). 0이면 부채꼴이 꺼진다.")]
    [Min(0f)]
    public float noFlashlightFocusedRadiusMultiplier = 0.7f;

    [Tooltip("플래시라이트 패시브가 없을 때 부채꼴 시야 각도(안쪽/바깥 모두)에 곱하는 배율. 클래스 배율 뒤에 곱한다 " +
        "(최종 = focusedVisionAngle x 클래스 배율 x 이 값). 사면 1(지금 크기). 0이면 부채꼴이 꺼진다.")]
    [Min(0f)]
    public float noFlashlightFocusedAngleMultiplier = 0.7f;

    [Header("클래스 - 이동속도 / 체력")]
    [Tooltip("스카우트 기본(걷기) 이동속도 배율 - 몬스터 추격 속도(monsterChaseSpeed, 고정값) 대비. " +
        "지금 값(약 0.974, 걷기 4.2)은 1보다 작아서 걷기만으로는 늑대·소리반응형 추격(4.3125)보다 느려 조금씩 따라잡힌다. " +
        "달리기(걷기 x scoutSprintSpeedMultiplier, 5.0)는 그 추격보다 빨라서 스태미나를 써야 거리를 벌릴 수 있다. " +
        "트래퍼/거너는 배율 1(기본 이동속도 그대로)을 쓴다.")]
    [Range(0.9f, 1.3f)]
    public float scoutMoveSpeedMultiplier = 1.08f;

    [Tooltip("스카우트 최대 체력 비율 (playerMaxHealth 대비, %) - 기준치. 이동속도가 빠른 대신 시야는 다른 클래스와 동일한 컨셉.")]
    public int scoutMaxHealthPercent = 100;

    [Tooltip("트래퍼 최대 체력 비율 (playerMaxHealth 대비, %). 근접전을 감당할 수 있는 확실한 맷집.")]
    public int trapperMaxHealthPercent = 130;

    [Tooltip("거너 최대 체력 비율 (playerMaxHealth 대비, %). 체력이 가장 낮은 대신 넓은 시야로 안전한 거리를 두고 싸우는 컨셉.")]
    public int gunnerMaxHealthPercent = 50;

    [Tooltip("스카우트의 스프린트 스태미나 소모 배율(다른 클래스 대비). 체력이 낮은데 지구력까지 약해서, " +
        "스프린트를 오래 쓰면 더 빨리 지치고 장기적으로 위험해지는 컨셉. 트래퍼/거너는 배율 1(기본)을 그대로 쓴다.")]
    public float scoutStaminaDrainMultiplier = 1.2f;

    [Tooltip("스카우트의 스프린트 추가 가속 배율 (스카우트 자신의 기본 이동속도 대비). 평소에 이미 몬스터보다 살짝 빠른 " +
        "대신, 위기 상황에서 폭발적으로 더 빨라지지는 못하는 컨셉이라 트래퍼/거너보다 낮게 잡는다.")]
    public float scoutSprintSpeedMultiplier = 1.1f;

    [Tooltip("트래퍼/거너의 스프린트 추가 가속 배율 (각자의 기본 이동속도 대비). 평소엔 스카우트보다 느리지만, " +
        "위기 상황에서는 폭발적으로 가속해 벗어날 수 있다.")]
    public float trapperGunnerSprintSpeedMultiplier = 1.3f;

    [Header("클래스 해금 가격 (마일리지) - 게임 시작 시 무료로 선택한 클래스는 이미 해금된 상태라 여기 가격과 " +
        "무관하게 장착만 하면 되고, 나머지 두 클래스만 여기 가격으로 구매해야 한다.")]
    [Tooltip("스카우트 클래스 해금 가격 (시작 시 무료로 고르지 않았을 경우)")]
    public int scoutUnlockPrice = 200;

    [Tooltip("트래퍼 클래스 해금 가격 (시작 시 무료로 고르지 않았을 경우)")]
    public int trapperUnlockPrice = 200;

    [Tooltip("거너 클래스 해금 가격 (시작 시 무료로 고르지 않았을 경우)")]
    public int gunnerUnlockPrice = 200;

    [Header("이동 속도")]
    [Tooltip("플레이어 기본(걷기) 이동속도")]
    public float playerMoveSpeed = 3.75f;

    [Tooltip("순찰형 몬스터(MonsterAI)의 순찰 이동속도")]
    public float patrolMonsterPatrolSpeed = 1.6f;

    [Tooltip("소리반응형 몬스터(SoundReactiveMonsterAI)의 배회 이동속도")]
    public float soundReactiveMonsterWanderSpeed = 2.4f;

    [Tooltip("몬스터 추격 속도(고정값). playerMoveSpeed 등 다른 수치가 바뀌어도 함께 변하지 않는 독립된 절대 수치다. " +
        "두 몬스터 타입(MonsterAI/SoundReactiveMonsterAI) 공통으로 적용된다.")]
    public float monsterChaseSpeed = 4.3125f;

    [Tooltip("도망가는 동물(고양이)/소리 내는 동물(레서판다, 둘 다 AnimalFlee 계열)이 평소 배회(Wander)할 때의 " +
        "이동속도. 원래는 얌전한 동물(코알라, AnimalWander)과 같은 값(0.8)으로 맞췄었는데, 너무 굼떠 보여서 25% 올렸다.")]
    public float animalWanderSpeed = 1.0f;

    [Tooltip("도망가는 동물/소리 내는 동물이 Alert 이후 Fleeing(도주) 상태로 전환됐을 때의 이동속도. " +
        "평소 배회 속도와 확실히 구분되도록 기존 값(2.5)보다 35% 빠르게 잡았다.")]
    public float animalFleeSpeed = 3.375f;

    [Header("동물 - 거북이 (AnimalTurtle)")]
    [Tooltip("스폰 풀에 더하는 거북이 프리팹 (VillageMapGenerator.animalPrefabs와 따로 둔다)")]
    public GameObject turtlePrefab;

    [Tooltip("스폰되는 동물 한 마리가 거북이일 확률 (0~1). 나머지는 기존 동물 풀에서 균등하게 뽑는다 - 총 마리 수는 그대로.")]
    [Range(0f, 1f)]
    public float turtleSpawnChance = 0.12f;

    [Tooltip("체크하면 한 줄 배치에서도 거북이가 나온다. 끄면 격자 배치에서만 나오고, 한 줄 배치는 예전과 같은 결과가 나온다.")]
    public bool turtleSpawnInLinearMode = false;

    [Tooltip("플레이어가 이 거리(칸) 안에 들어오면 놀란 뒤 도망친다")]
    public float turtleDetectRadius = 5f;

    [Tooltip("놀란 뒤 도망치기 시작할 때까지의 시간(초). 도주 속도가 걷기보다 빨라서, 이 틈에 스프린트로 다가가야 잡을 수 있다.")]
    public float turtleAlertDuration = 0.65f;

    [Tooltip("한 번 도망칠 때 움직이는 거리(칸). 다 가면 등껍질 속에 숨는다.")]
    public float turtleFleeDistance = 2f;

    [Tooltip("거북이가 평소 배회할 때의 이동속도 (다른 동물은 animalWanderSpeed)")]
    public float turtleWanderSpeed = 0.8f;

    [Tooltip("거북이가 도망칠 때의 이동속도 (고정값 - 플레이어 속도와 무관)")]
    public float turtleFleeSpeed = 0.8f;

    [Tooltip("숨어 있는 동안 플레이어가 이 거리(칸) 밖에 turtleEmergeDelay초 있으면 나온다")]
    public float turtleHideRadius = 5f;

    [Tooltip("플레이어가 숨음 반경 밖에 이만큼(초) 계속 있으면 나온다")]
    public float turtleEmergeDelay = 3f;

    [Tooltip("플레이어가 계속 가까이 있어도 이만큼(초) 숨어 있으면 나온다")]
    public float turtleMaxHiddenTime = 15f;

    [Tooltip("체크하면 마취(수면)에 맞았을 때 도주/숨기를 바로 멈추고 잠들어 들 수 있다. 끄면 도망치거나 숨어 있는 동안은 마취가 듣지 않는다.")]
    public bool turtleSleepInterruptsHiding = true;

    [Tooltip("숨은 거북이에게 E를 눌렀을 때 자막을 다시 띄울 수 있을 때까지의 시간(초)")]
    public float turtleHiddenMessageCooldown = 2f;

    [Tooltip("거북이 무게 범위 (임시값 - 다른 동물은 1~10)")]
    public int turtleMinWeight = 4;
    public int turtleMaxWeight = 11;

    [Header("동물 - 거위 (AnimalGoose)")]
    [Tooltip("스폰 풀에 더하는 거위 프리팹 (VillageMapGenerator.animalPrefabs와 따로 둔다)")]
    public GameObject goosePrefab;

    [Tooltip("스폰되는 동물 한 마리가 거위일 확률 (0~1). 거북이 확률과 겹치지 않게 그 다음 구간을 쓰고, 나머지는 기존 동물 풀에서 " +
        "균등하게 뽑는다 - 총 마리 수는 그대로. 0.184는 거위를 뺀 다른 동물 4종 평균(20.4%)의 약 90%다.")]
    [Range(0f, 1f)]
    public float gooseSpawnChance = 0.184f;

    [Tooltip("체크하면 한 줄 배치에서도 거위가 나온다. 끄면 격자 배치에서만 나오고, 한 줄 배치는 예전과 같은 결과가 나온다.")]
    public bool gooseSpawnInLinearMode = false;

    [Tooltip("플레이어가 이 거리(칸) 안에 들어오면 놀란 뒤 날아서 도망친다 (고양이 AnimalFlee.alertRange와 같은 값)")]
    public float gooseDetectRadius = 3f;

    [Tooltip("거위가 평소 배회할 때의 이동속도 (웜뱃 AnimalWander.wanderSpeed 0.8의 0.4배)")]
    public float gooseWanderSpeed = 0.32f;

    [Tooltip("거위가 날아서 도망칠 때의 이동속도 (고정값). 플레이어 스프린트 최대 속도(러닝화 없이, 스카우트 4.3125 x 1.08 x 1.1 = 5.12325)의 1.4배. " +
        "마취 다트 속도(PlayerWeaponController.dartSpeed 12)의 약 60%라 날아가는 중에도 맞출 수 있다.")]
    public float gooseFleeSpeed = 7.17255f;

    [Tooltip("한 번 도망칠 때 날아가는 거리(칸). 다 가면 멈춘다. 이만큼 갈 수 없으면 걸어서 갈 수 있는 가장 먼 곳까지 간다.")]
    public float gooseFleeDistance = 24f;

    [Tooltip("도망을 마친 뒤 제자리에 멈춰 있는 시간(초). 끝났을 때 플레이어가 감지 반경(gooseDetectRadius) 안에 있으면 바로 다시 도망치고, 밖이면 느리게 배회한다.")]
    public float gooseRestDuration = 0.5f;

    [Tooltip("마취총/폭탄에 맞은 뒤 제자리에서 쓰러지는 동작(시트 6번째 줄 8프레임)을 하는 시간(초). 이 동안은 들 수 없고, 끝나면 기절(수면)한다. " +
        "다시 맞아도 늘어나지 않는다. 0.8 = 8프레임 / 10fps(프리팹 SimpleFrameAnimator.frameRate)로 애니메이션 한 번 길이다.")]
    public float gooseDownDuration = 0.8f;

    [Tooltip("거위 무게 범위 (스폰마다 이 사이의 정수, 양 끝 포함)")]
    public int gooseMinWeight = 14;
    public int gooseMaxWeight = 21;

    /// <summary>스카우트의 기본(걷기) 이동속도. 몬스터 추격 속도(고정값)에 scoutMoveSpeedMultiplier를 곱해 구한다.</summary>
    public float ScoutMoveSpeed => monsterChaseSpeed * scoutMoveSpeedMultiplier;

    [Header("스태미나")]
    [Tooltip("최대 스태미나")]
    public float maxStamina = 85f;

    [Tooltip("스프린트 중 초당 소모되는 스태미나")]
    public float sprintStaminaDrainPerSecond = 18f;

    [Tooltip("스프린트를 하지 않을 때 초당 회복되는 스태미나")]
    public float staminaRegenPerSecond = 15f;

    [Tooltip("스태미나가 0이 된 직후 스프린트를 다시 쓸 수 없는 탈진 시간(초)")]
    public float staminaExhaustionCooldown = 1.5f;

    [Header("Day 목표")]
    [Tooltip("첫날(사이클 1)에 구조해야 하는 목표 마릿수. 그날의 목표 = 이 값 + (사이클 - 1) x targetRescueIncreasePerDay")]
    public int targetRescueCount = 3;

    [Tooltip("사이클(날)이 하나 넘어갈 때마다 목표 마릿수가 늘어나는 양")]
    public int targetRescueIncreasePerDay = 2;

    [Tooltip("이 사이클(순찰) 수를 목표 달성과 함께 완주하면 게임 클리어 화면이 뜬다. 예: 2면 " +
        "2번째 사이클 정산에서 목표를 달성하는 순간 클리어된다.")]
    public int totalCyclesToWin = 2;

    [Header("마을 시간 (VillageScene에 있는 동안만 흐른다)")]
    [Tooltip("1~5구간이 시작하는 누적 시각(초). 5개, 오름차순. 마지막(5구간)은 끝없이 이어진다. 사이클과 무관하게 항상 같다.")]
    public float[] villagePhaseStartSeconds = { 0f, 180f, 360f, 540f, 600f };

    [Tooltip("2~5구간이 시작하는 순간 자막으로 한 번 띄우는 문구. 4개, 2구간부터 순서대로. 1구간 시작은 알리지 않는다.")]
    public string[] villagePhaseNotices =
    {
        "해가 기울고 있다. 마을 공기가 달라졌다.",
        "어둠이 짙어진다. 서두르는 게 좋겠다.",
        "밤이 깊었다. 무언가 깨어나고 있다.",
        "밤이 깊었다. 몬스터가 계속 몰려온다!",
    };

    /// <summary>그 구간이 시작할 때 띄울 문구. 2~5구간만 있고, 1구간이나 문구가 비어 있으면 null.</summary>
    public string GetVillagePhaseNotice(int phase)
    {
        int index = phase - 2;
        if (villagePhaseNotices == null || index < 0 || index >= villagePhaseNotices.Length) return null;
        return string.IsNullOrEmpty(villagePhaseNotices[index]) ? null : villagePhaseNotices[index];
    }

    // 예전 이름(weepingAngel*)으로 저장된 값을 그대로 읽는다(FormerlySerializedAs) - 우는천사 자리를 박쥐가 이어받았다.
    [Header("몬스터 - 박쥐 (BatMonsterAI, 예전 우는천사 자리. 나오는 날·수는 날짜별 표 dayMonsterPlans)")]
    [Tooltip("박쥐 프리팹. 날짜별 표가 비어 있을 때 맵 생성 스폰 풀(MonsterSpawnPool)에 더한다.")]
    public GameObject batPrefab;
    [Tooltip("맵 생성 몬스터 한 마리가 박쥐일 확률 (0~1). 총 마리 수는 그대로다. 격자 배치는 날짜별 표(dayMonsterPlans)가 비어 있을 때만 쓴다. " +
        "실제 확률은 이 값 x batSpawnRateMultiplier이고, 맵 생성은 마을 시간 0초라 batEarliestVillageSeconds가 0보다 크면 박쥐가 나오지 않는다(MonsterSpawnPool).")]
    [Range(0f, 1f)]
    public float batSpawnChance = 0.15f;
    [Tooltip("박쥐 등장 비율 배율(0~1). 날짜별 표의 박쥐 자리(맵 생성 mapMonsters, 구간 소환 항목, 그날 종류에서 고르는 항목이 박쥐를 고른 경우)가 " +
        "박쥐로 남는 비율이다. 나머지는 그날 다른 몬스터가 지금 비율대로 대신한다(총 마리 수는 그대로). " +
        "맵 생성은 종류별 수를 비율대로 나눠 정수로 맞추고(큰 나머지 순), 시간 소환은 한 마리마다 맵 시드·구간·항목·번호로 정한 난수로 고른다(같은 Day 재진입에서 같은 결과).")]
    [Range(0f, 1f)]
    public float batSpawnRateMultiplier = 0.25f;
    [Tooltip("박쥐가 나올 수 있는 가장 이른 마을 시간(초). 이보다 이른 박쥐 자리(맵 생성 = 0초, 시간 소환은 예정 시각 = 구간 시작 + 간격 x 차례)는 " +
        "그날 다른 몬스터가 지금 비율대로 대신한다. 0이면 제한 없음.")]
    [Min(0f)]
    public float batEarliestVillageSeconds = 60f;
    [Tooltip("날마다 마을 시간이 batEarliestVillageSeconds가 되면 따로 소환하는 박쥐 수(최소 출현 보장, 0이면 없음). batSpawnRateMultiplier와 상관없이 늘 박쥐로 나온다. " +
        "나머지 박쥐 자리(날짜별 표)는 그대로 batSpawnRateMultiplier 비율을 따른다. 소환은 VillageMonsterSpawner가 시간 소환과 같은 규칙(자리·상한·재진입)으로 한다.")]
    [Min(0)]
    public int batGuaranteedPerDay = 1;

    /// <summary>프리팹이 박쥐(BatMonsterAI)인지.</summary>
    public static bool IsBatPrefab(GameObject prefab) => prefab != null && prefab.GetComponent<BatMonsterAI>() != null;

    /// <summary>마을 시간 seconds에 나오는 박쥐 자리가 박쥐로 남는 비율: batEarliestVillageSeconds 전이면 0, 그 뒤면 batSpawnRateMultiplier.</summary>
    public float GetBatSpawnRate(float villageSeconds) => villageSeconds < batEarliestVillageSeconds ? 0f : Mathf.Clamp01(batSpawnRateMultiplier);
    [Tooltip("체크하면 한 줄 배치에서도 박쥐가 맵 생성으로 나온다. 끄면 격자 배치에서만 나오고, 한 줄 배치는 예전과 같은 결과가 나온다.")]
    public bool batSpawnInLinearMode = false;
    [Tooltip("놀람 전 돌진과 놀람 후 추격 속도. 플레이어 스프린트 최고 속도(러닝화 없이, 스카우트 5.12325)의 약 1.64배.")]
    [FormerlySerializedAs("weepingAngelSpeed")] public float batSpeed = 8.4f;

    [Tooltip("놀람 후 배회 속도(추격보다 훨씬 느리게)")]
    [FormerlySerializedAs("weepingAngelWanderSpeed")] public float batWanderSpeed = 1.5f;

    [Tooltip("놀람 후 플레이어가 이 거리(칸) 안이면 추격하고, 밖이면 배회한다. 늑대가 플레이어를 발견하는 거리(patrolMonsterDetectRange)와 같은 값으로 맞춰 둔다. " +
        "놀람 전(스폰 직후)에는 거리 제한 없이 플레이어에게 날아온다.")]
    [FormerlySerializedAs("weepingAngelChaseRange")] public float batChaseRange = 4.05f;

    [Tooltip("접촉 데미지 = 맞는 순간 플레이어 최대 체력(GameManager.MaxHealth) x 이 비율(반올림). 0.8이면 스카우트 100→80, 트래퍼 130→104, 거너 50→40")]
    [Range(0f, 1f)]
    [FormerlySerializedAs("weepingAngelCatchDamageRatio")] public float batCatchDamageRatio = 0.8f;

    [Tooltip("이 거리 안으로 들어오면 접촉으로 판정한다(늑대·소리반응형과 같은 값)")]
    [FormerlySerializedAs("weepingAngelCatchRange")] public float batCatchRange = 0.7f;

    [Tooltip("놀람 후 배회 반경(칸) - 스폰된 자리 주변. 소리반응형 프리팹의 wanderRadius와 같은 시작값")]
    [FormerlySerializedAs("weepingAngelWanderRadius")] public float batWanderRadius = 5f;

    [Tooltip("배회 목적지에 도착한 뒤 기다리는 시간 범위(초). 소리반응형 프리팹의 wanderWaitMin/Max와 같은 시작값")]
    [FormerlySerializedAs("weepingAngelWanderWaitMin")] public float batWanderWaitMin = 1f;
    [FormerlySerializedAs("weepingAngelWanderWaitMax")] public float batWanderWaitMax = 3f;

    [Tooltip("추격하며 움직이는 동안 경고음을 반복하는 간격(초)")]
    [FormerlySerializedAs("weepingAngelWarningInterval")] public float batWarningInterval = 1.5f;

    [Tooltip("맞으면 도망가는 거리 = 거위 도망 거리(gooseFleeDistance) x 이 비율. 도망 속도는 거위 도망 속도(gooseFleeSpeed) 그대로. 체력은 늑대보다 1 낮다(BatMonster 프리팹의 MonsterHealth.maxHealthOffset).")]
    [Range(0f, 2f)]
    public float batFleeDistanceRatio = 0.5f;

    /// <summary>박쥐가 맞을 때마다 도망가는 거리(칸) = 거위 도망 거리 x batFleeDistanceRatio.</summary>
    public float BatFleeDistance => gooseFleeDistance * batFleeDistanceRatio;

    [Header("몬스터 - 호저 (PorcupineMonsterAI, 제자리 터렛. 나오는 날·수는 날짜별 표 dayMonsterPlans)")]
    [Tooltip("맵 생성 스폰 풀에 더하는 호저 프리팹 (MonsterSpawnPool, VillageMapGenerator.monsterPrefabs와 따로 둔다)")]
    public GameObject porcupinePrefab;
    [Tooltip("맵 생성 몬스터 한 마리가 호저일 확률 (0~1). 총 마리 수는 그대로다.")]
    [Range(0f, 1f)]
    public float porcupineSpawnChance = 0.2f;
    [Tooltip("체크하면 한 줄 배치에서도 호저가 나온다. 끄면 격자 배치에서만 나오고, 한 줄 배치는 예전과 같은 결과가 나온다.")]
    public bool porcupineSpawnInLinearMode = false;
    [Tooltip("이 거리(칸) 안에 있고 사이를 벽·장애물이 막지 않으면 플레이어가 호저 시야에 들어온 것으로 본다. 가시 사거리와 같게 시작한다.")]
    public float porcupineSightRange = 8f;
    [Tooltip("가시를 한 발씩 쏘는 시각(초, 예고 시작 = 가시 준비 소리 시작부터, 오름차순). 소리(Assets/Audio/Monsters/porcupine_quill_rattle.ogg) 속에서 " +
        "\"탁\" 하고 튀는 순간들이다 - 발 수 = 칸 수. 첫 칸까지가 예고(가시를 세우고 떠는 시간)다. 한 번(소리 한 번)에 쏜 가시는 몇 발이 맞아도 피해는 한 발만 들어간다(PorcupineVolley).")]
    public float[] porcupineShotTimes = { 0.87f, 1.00f, 1.35f, 1.55f, 1.85f };
    [Tooltip("한 번 쏜 뒤 다음에 쏘기까지의 간격(초, 앞 예고 시작부터 다음 예고 시작까지 = 첫 발부터 첫 발까지). 마지막 발 시각보다 짧으면 마지막 발 직후 다음 예고를 시작한다.")]
    public float porcupineVolleyInterval = 2.5f;
    [Tooltip("가시 한 발이 플레이어에게 주는 피해(%).")]
    public int porcupineQuillDamage = 20;
    [Tooltip("가시 사거리(칸).")]
    public float porcupineQuillRange = 8f;
    [Tooltip("가시 속도(칸/초).")]
    public float porcupineQuillSpeed = 9f;
    [Tooltip("호저 시체 무게(늑대 wolfCorpseWeight와 따로 정한다).")]
    public int porcupineCorpseWeight = 12;

    [Header("몬스터 - 코뿔소 (RhinoMonsterAI, 돌진형. 나오는 날·수는 날짜별 표 dayMonsterPlans)")]
    [Tooltip("맵 생성 스폰 풀에 더하는 코뿔소 프리팹 (MonsterSpawnPool). 몸이 커서 스폰 자리는 몸 상자(ISpawnFootprint)로 겹침을 검사한다.")]
    public GameObject rhinoPrefab;
    [Tooltip("맵 생성 몬스터 한 마리가 코뿔소일 확률 (0~1). 총 마리 수는 그대로다.")]
    [Range(0f, 1f)]
    public float rhinoSpawnChance = 0.1f;
    [Tooltip("체크하면 한 줄 배치에서도 코뿔소가 나온다. 끄면 격자 배치에서만 나오고, 한 줄 배치는 예전과 같은 결과가 나온다.")]
    public bool rhinoSpawnInLinearMode = false;
    [Tooltip("평소 배회 걷기 속도(칸/초).")]
    public float rhinoWalkSpeed = 1f;
    [Tooltip("배회할 때 처음 자리에서 이 반경(칸) 안의 지점으로 걷는다.")]
    public float rhinoWanderRadius = 4f;
    [Tooltip("배회 지점에 도착한 뒤 서 있는 시간(초) 범위.")]
    public float rhinoWanderWaitMin = 1.5f;
    public float rhinoWanderWaitMax = 3f;
    [Tooltip("이 거리(칸) 안에 있고 사이를 벽·장애물이 막지 않으면 플레이어를 발견하고 차징한다.")]
    public float rhinoDetectRange = 6f;
    [Tooltip("차징 시간(초). 제자리에서 플레이어를 보고, 끝나는 순간의 플레이어 방향으로 돌진 방향을 고정한다.")]
    public float rhinoChargeDuration = 1f;
    [Tooltip("돌진 속도(칸/초).")]
    public float rhinoDashSpeed = 9f;
    [Tooltip("돌진 거리(칸). 일직선, 도중에 방향을 바꾸지 않는다.")]
    public float rhinoDashDistance = 8f;
    [Tooltip("돌진 중 플레이어에게 닿으면 주는 피해(%). 돌진 한 번에 한 번만.")]
    public int rhinoDashDamage = 45;
    [Tooltip("돌진 중 몸 가운데에서 이 거리(칸) 안에 플레이어가 들어오면 닿은 것으로 본다.")]
    public float rhinoDashHitRadius = 1.5f;
    [Tooltip("돌진이 끝난 뒤 멈칫(recover)하는 시간(초). 그 뒤 다시 걷는다.")]
    public float rhinoRecoverDuration = 1.5f;
    [Tooltip("돌진 중 벽·장애물에 부딪히면 그 자리에서 멈추고 이 시간(초) 동안 기절한다.")]
    public float rhinoWallStunDuration = 2f;
    [Tooltip("코뿔소 시체 무게.")]
    public int rhinoCorpseWeight = 25;

    [Header("장애물 가림 반투명 (ObstacleOccluderFade)")]
    [Tooltip("장애물(나무·덤불 등)이 플레이어·동물·몬스터를 가릴 때 흐려지는 불투명도. 1이면 흐려지지 않는다.")]
    [Range(0f, 1f)] public float occluderFadeAlpha = 0.45f;
    [Tooltip("흐려지고 돌아오는 속도(초당 불투명도 변화).")]
    [Min(0.01f)] public float occluderFadeSpeed = 6f;
    [Tooltip("캐릭터 그림 넓이 중 이 비율 이상을 장애물 그림이 덮어야 가린다고 본다.")]
    [Range(0f, 1f)] public float occluderMinCover = 0.2f;
    [Tooltip("동물·몬스터는 플레이어에게서 이 거리(칸) 안에 있을 때만 가림 판정을 한다. 플레이어는 항상 한다.")]
    [Min(0f)] public float occluderTargetRadius = 10f;

    [Header("손맛 - 화면 흔들림·히트스톱·피격 깜빡임·파티클 (HitFeel)")]
    [Tooltip("끄면 화면 흔들림이 전혀 없다(멀미 대응, 카메라가 따라가는 상태로 캡처하는 테스트용).")]
    public bool screenShakeEnabled = true;
    [Tooltip("흔들림 '중' 세기(칸): 폭탄 폭발, 플레이어 피격, 코뿔소 벽 충돌. 1080p에서 1칸 ≈ 96px.")]
    [Min(0f)] public float shakeMediumAmplitude = 0.09f;
    [Tooltip("흔들림 '중' 시간(초). 이 시간 동안 세기가 0까지 선형으로 줄어든다.")]
    [Min(0f)] public float shakeMediumDuration = 0.22f;
    [Tooltip("흔들림 '중' 방향을 바꾸는 횟수(초당).")]
    [Min(1f)] public float shakeMediumFrequency = 25f;
    [Tooltip("흔들림 '약' 세기(칸): 그물 명중, 몬스터 쓰러짐.")]
    [Min(0f)] public float shakeWeakAmplitude = 0.04f;
    [Tooltip("흔들림 '약' 시간(초).")]
    [Min(0f)] public float shakeWeakDuration = 0.10f;
    [Tooltip("흔들림 '약' 방향을 바꾸는 횟수(초당).")]
    [Min(1f)] public float shakeWeakFrequency = 30f;
    [Tooltip("맞은 대상의 그림(애니메이션)만 이 시간(초) 동안 멈춘다. 이동·AI·Time.timeScale은 그대로다.")]
    [Min(0f)] public float hitStopDuration = 0.05f;
    [Tooltip("플레이어가 맞았을 때 몸 그림 깜빡임 색과 시간(몬스터 피격 깜빡임과 같은 값).")]
    public Color playerHurtFlashColor = new Color(1f, 0.25f, 0.25f, 1f);
    [Min(0f)] public float playerHurtFlashDuration = 0.15f;
    [Tooltip("타격 파티클 재질. 빛을 받는 재질(Sprite-Lit-Default)이어야 시야 밖에서 보이지 않는다. 비우면 파티클을 만들지 않는다.")]
    public Material hitParticleMaterial;

    [Header("밈 - 코뿔소 기절 별·수의사 말풍선 (DizzyStars, ClerkSpeechBubble). 그림은 Tools > Memes > Build Meme Sprites가 만든다")]
    [Tooltip("코뿔소가 벽에 부딪혀 기절한 동안 머리 위를 도는 별 그림(7x7 도트, PPU 16). 비우면 별을 띄우지 않는다.")]
    public Sprite dizzyStarSprite;
    [Tooltip("도는 별 수.")]
    [Min(1)] public int dizzyStarCount = 3;
    [Tooltip("별 궤도 타원의 반지름(칸, 가로·세로).")]
    public Vector2 dizzyStarOrbitRadius = new Vector2(0.5f, 0.1875f);
    [Tooltip("별이 1초에 도는 바퀴 수.")]
    [Min(0f)] public float dizzyStarTurnsPerSecond = 0.9f;
    [Tooltip("수의사 말풍선 몸통(9-slice, 테두리 4도트).")]
    public Sprite clerkBubbleSprite;
    [Tooltip("수의사 말풍선 꼬리(아래로 뾰족).")]
    public Sprite clerkBubbleTailSprite;
    [Tooltip("말풍선이 떠 있는 시간(초). 끝나기 전 0.2초 동안 흐려진다.")]
    [Min(0.1f)] public float clerkBubbleDuration = 2.6f;

    [Header("날짜별 몬스터 출현 - 맵 생성 수 + 구간별 추가 소환 (VillageMapGenerator 격자 배치, VillageMonsterSpawner)")]
    [Tooltip("날짜별 표. 0번이 1일차, 1번이 2일차… 표보다 뒤의 날은 마지막 줄을 그대로 쓴다. " +
        "맵 생성(mapMonsters)은 격자 배치에서 종류별 수 그대로 나온다(비율 추첨 없음). 구간별 추가 소환(phaseSpawns)은 배치 방식과 상관없이 쓴다. " +
        "표가 비어 있으면 격자 맵은 예전처럼 gridMonsterTotal과 비율 추첨으로 만들고, 구간별 추가 소환은 하지 않는다.")]
    public DayMonsterPlan[] dayMonsterPlans = new DayMonsterPlan[0];

    [Tooltip("마을 전체에 살아 있는 몬스터 수 상한(맵 생성 때 스폰된 몬스터 포함). 닿으면 소환을 멈추고, 처치해서 줄어들면 다시 소환한다.")]
    public int villageMonsterCap = 60;

    [Tooltip("추가 소환 위치가 플레이어에게서 떨어져야 하는 최소 거리(칸).")]
    public float villageSpawnMinPlayerDistance = 15f;

    /// <summary>하루치 몬스터 출현 표: 맵 생성 종류별 수와 1~5구간 추가 소환 목록.</summary>
    [Serializable]
    public class DayMonsterPlan
    {
        [Tooltip("표시용 이름(예: 1일차). 동작에는 쓰지 않는다.")]
        public string label;
        [Tooltip("마을에 들어갈 때 맵 생성으로 놓는 몬스터. 종류별 수 그대로 놓는다(격자 배치).")]
        public MonsterCount[] mapMonsters = new MonsterCount[0];
        [Tooltip("1~5구간에 들어갈 때부터 추가로 소환할 목록. 5개, 1구간부터 순서대로.")]
        public VillagePhaseSpawnList[] phaseSpawns =
        {
            new VillagePhaseSpawnList(), new VillagePhaseSpawnList(), new VillagePhaseSpawnList(), new VillagePhaseSpawnList(), new VillagePhaseSpawnList(),
        };
    }

    /// <summary>몬스터 종류 하나와 마릿수.</summary>
    [Serializable]
    public class MonsterCount
    {
        public GameObject monsterPrefab;
        [Min(0)] public int count;
    }

    /// <summary>구간 하나의 추가 소환 목록.</summary>
    [Serializable]
    public class VillagePhaseSpawnList
    {
        public VillageSpawnEntry[] entries = new VillageSpawnEntry[0];
    }

    /// <summary>추가 소환 항목 하나. 구간에 들어갈 때 initialCount마리를 한 번에, 그 뒤 intervalSeconds초마다 intervalCount마리씩 소환해
    /// 모두 count마리가 될 때까지 소환한다. 간격 소환이 필요 없으면 intervalCount와 intervalSeconds를 0으로 둔다(한 번만 소환).</summary>
    [Serializable]
    public class VillageSpawnEntry
    {
        [Tooltip("소환할 몬스터 프리팹. 기존 늑대(PatrolMonster), 소리반응형(SoundReactiveMonster), MonsterSpawnPool의 새 종류 프리팹 모두 된다.")]
        public GameObject monsterPrefab;
        [Tooltip("켜면 monsterPrefab 대신 한 마리마다 그날 나올 수 있는 종류(그날 맵 생성 종류 + 그날 구간 소환 프리팹) 중 하나를 고른다. " +
            "같은 Day 안에서는 같은 번호에 항상 같은 종류가 나온다.")]
        public bool pickFromDayTypes;
        [Tooltip("이 항목으로 소환하는 총 마릿수")]
        public int count;
        [Tooltip("구간에 들어갈 때 한 번에 소환하는 수")]
        public int initialCount;
        [Tooltip("이후 간격마다 소환하는 수. 0이면 간격 소환 없음")]
        public int intervalCount;
        [Tooltip("간격(초). 0이면 간격 소환 없음. 마을에서 흐르는 시간 기준이라 일시정지 중에는 멈춘다")]
        public float intervalSeconds;
    }

    /// <summary>그 날(1부터)의 표. 표보다 뒤의 날은 마지막 줄, 표가 비어 있으면 null.</summary>
    public DayMonsterPlan GetDayMonsterPlan(int day)
    {
        if (dayMonsterPlans == null || dayMonsterPlans.Length == 0) return null;
        return dayMonsterPlans[Mathf.Clamp(day - 1, 0, dayMonsterPlans.Length - 1)];
    }

    /// <summary>그 날 맵 생성 몬스터를 종류별 수만큼 펼친 목록(표 순서). 표가 비어 있으면 null - 호출하는 쪽이 예전 방식(gridMonsterTotal + 비율 추첨)을 쓴다.
    /// 박쥐 자리는 맵 생성 시각(마을 시간 0초)의 박쥐 비율(GetBatSpawnRate)만 박쥐로 남기고, 나머지는 다른 종류가 표의 비율대로 대신한다
    /// (종류별 기대 수를 큰 나머지 순으로 정수로 맞춘다 - 난수 없음, 총 마리 수는 그대로).</summary>
    public List<GameObject> GetMapMonsterList(int day)
    {
        DayMonsterPlan plan = GetDayMonsterPlan(day);
        if (plan == null) return null;
        List<GameObject> list = new List<GameObject>();
        if (plan.mapMonsters == null) return list;

        // 종류별 수(표 순서, 같은 프리팹이 여러 줄이면 합친다).
        List<GameObject> kinds = new List<GameObject>();
        List<int> counts = new List<int>();
        foreach (MonsterCount m in plan.mapMonsters)
        {
            if (m == null || m.monsterPrefab == null || m.count <= 0) continue;
            int k = kinds.IndexOf(m.monsterPrefab);
            if (k < 0) { kinds.Add(m.monsterPrefab); counts.Add(m.count); }
            else counts[k] += m.count;
        }

        int bats = 0, others = 0;
        for (int k = 0; k < kinds.Count; k++)
        {
            if (IsBatPrefab(kinds[k])) bats += counts[k];
            else others += counts[k];
        }
        if (bats > 0 && others > 0)
        {
            float batRate = GetBatSpawnRate(0f);
            float freed = bats * (1f - batRate);
            int total = bats + others;
            float[] want = new float[kinds.Count];
            int[] final = new int[kinds.Count];
            int assigned = 0;
            for (int k = 0; k < kinds.Count; k++)
            {
                want[k] = IsBatPrefab(kinds[k]) ? counts[k] * batRate : counts[k] + freed * counts[k] / others;
                final[k] = Mathf.FloorToInt(want[k] + 1e-4f);
                assigned += final[k];
            }
            // 남은 자리는 나머지가 큰 종류부터 하나씩(같으면 표 앞쪽 먼저).
            List<int> order = new List<int>();
            for (int k = 0; k < kinds.Count; k++) order.Add(k);
            order.Sort((a, b) =>
            {
                int c = (want[b] - final[b]).CompareTo(want[a] - final[a]);
                return c != 0 ? c : a.CompareTo(b);
            });
            for (int i = 0; assigned < total; i = (i + 1) % order.Count, assigned++) final[order[i]]++;
            for (int k = 0; k < kinds.Count; k++) counts[k] = final[k];
        }

        for (int k = 0; k < kinds.Count; k++)
            for (int i = 0; i < counts[k]; i++) list.Add(kinds[k]);
        return list;
    }

    /// <summary>시간 소환 항목의 ordinal번째 개체가 나올 예정 마을 시각(초): 처음 소환분(initialCount)은 구간 시작, 간격 소환분은 구간 시작 + 간격 x 차례.
    /// 자리를 못 찾거나 상한에 걸려 늦게 나올 수는 있어도 이보다 일찍 나오지는 않는다.</summary>
    public float GetScheduledSpawnSeconds(VillageSpawnEntry entry, int phase, int ordinal)
    {
        float start = GameManager.GetVillagePhaseStartSeconds(phase, this);
        if (entry == null) return start;
        int initial = Mathf.Clamp(entry.initialCount, 0, entry.count);
        if (ordinal < initial || entry.intervalCount <= 0 || entry.intervalSeconds <= 0f) return start;
        return start + ((ordinal - initial) / entry.intervalCount + 1) * entry.intervalSeconds;
    }

    /// <summary>시간 소환 한 마리의 박쥐 비율 적용. prefab이 박쥐가 아니면 그대로 돌려준다. 박쥐면 예정 시각의 박쥐 비율(GetBatSpawnRate)로 박쥐로 남기고,
    /// 아니면 그날 다른 몬스터가 지금 비율대로 대신한다: 그날 종류에서 고르는 항목은 박쥐를 뺀 그날 종류에서 고르게(원래도 고르게 뽑는다),
    /// 박쥐가 적힌 항목은 그날 맵 생성 표의 박쥐 아닌 종류별 수 비율로(표에 없으면 박쥐를 뺀 그날 종류에서 고르게). 대신할 종류가 없으면 박쥐 그대로.
    /// rng는 호출하는 쪽이 개체마다 정해진 시드로 만든다(같은 Day 재진입에서 같은 결과).</summary>
    public GameObject LimitTimedBat(int day, VillageSpawnEntry entry, int phase, int ordinal, GameObject prefab, System.Random rng)
    {
        if (!IsBatPrefab(prefab) || entry == null || rng == null) return prefab;
        if (rng.NextDouble() < GetBatSpawnRate(GetScheduledSpawnSeconds(entry, phase, ordinal))) return prefab;

        List<GameObject> kinds = new List<GameObject>();
        List<float> weights = new List<float>();
        DayMonsterPlan plan = GetDayMonsterPlan(day);
        if (!entry.pickFromDayTypes && plan?.mapMonsters != null)
        {
            foreach (MonsterCount m in plan.mapMonsters)
            {
                if (m == null || m.monsterPrefab == null || m.count <= 0 || IsBatPrefab(m.monsterPrefab)) continue;
                int k = kinds.IndexOf(m.monsterPrefab);
                if (k < 0) { kinds.Add(m.monsterPrefab); weights.Add(m.count); }
                else weights[k] += m.count;
            }
        }
        if (kinds.Count == 0)
        {
            foreach (GameObject t in GetDayMonsterTypes(day))
            {
                if (IsBatPrefab(t)) continue;
                kinds.Add(t);
                weights.Add(1f);
            }
        }
        if (kinds.Count == 0) return prefab;

        float total = 0f;
        foreach (float w in weights) total += w;
        double pick = rng.NextDouble() * total;
        for (int k = 0; k < kinds.Count; k++)
        {
            pick -= weights[k];
            if (pick < 0) return kinds[k];
        }
        return kinds[kinds.Count - 1];
    }

    /// <summary>그 날, 그 구간(1~5)의 추가 소환 항목. 없으면 빈 배열.</summary>
    public VillageSpawnEntry[] GetVillagePhaseSpawns(int day, int phase)
    {
        DayMonsterPlan plan = GetDayMonsterPlan(day);
        int index = phase - 1;
        if (plan?.phaseSpawns == null || index < 0 || index >= plan.phaseSpawns.Length || plan.phaseSpawns[index] == null) return new VillageSpawnEntry[0];
        return plan.phaseSpawns[index].entries ?? new VillageSpawnEntry[0];
    }

    /// <summary>그 날 나올 수 있는 몬스터 종류: 맵 생성 종류(수가 1 이상) + 구간 소환에 직접 적힌 프리팹. 표 순서, 중복 없음.</summary>
    public List<GameObject> GetDayMonsterTypes(int day)
    {
        List<GameObject> types = new List<GameObject>();
        DayMonsterPlan plan = GetDayMonsterPlan(day);
        if (plan == null) return types;
        if (plan.mapMonsters != null)
            foreach (MonsterCount m in plan.mapMonsters)
                if (m != null && m.monsterPrefab != null && m.count > 0 && !types.Contains(m.monsterPrefab)) types.Add(m.monsterPrefab);
        if (plan.phaseSpawns != null)
            foreach (VillagePhaseSpawnList list in plan.phaseSpawns)
            {
                if (list?.entries == null) continue;
                foreach (VillageSpawnEntry e in list.entries)
                    if (e != null && !e.pickFromDayTypes && e.monsterPrefab != null && e.count > 0 && !types.Contains(e.monsterPrefab)) types.Add(e.monsterPrefab);
            }
        return types;
    }

    /// <summary>항목이 실제로 소환할 수 있는지: 마릿수가 있고, 프리팹이 있거나 그날 종류에서 고르는 항목이면서 그날 종류가 하나라도 있다.</summary>
    public bool IsUsableSpawnEntry(int day, VillageSpawnEntry entry)
    {
        if (entry == null || entry.count <= 0) return false;
        return entry.pickFromDayTypes ? GetDayMonsterTypes(day).Count > 0 : entry.monsterPrefab != null;
    }

    /// <summary>그 날 어느 구간에든 소환할 항목이 하나라도 있는지.</summary>
    public bool HasAnyVillagePhaseSpawns(int day)
    {
        for (int phase = 1; phase <= GameManager.VillagePhaseCount; phase++)
            foreach (VillageSpawnEntry entry in GetVillagePhaseSpawns(day, phase))
                if (IsUsableSpawnEntry(day, entry)) return true;
        return false;
    }

    [Header("정산 (마일리지)")]
    [Tooltip("구조한 동물 무게 1kg당 지급되는 마일리지")]
    public int mileagePerWeight = 10;

    [Tooltip("목표 마릿수를 달성했을 때 추가로 지급되는 보너스 마일리지")]
    public int targetBonusMileage = 50;

    [Header("무기 - 포획망")]
    [Tooltip("포획망 한 번 휘두를 때 몬스터에게 주는 데미지. 근접이라 리스크가 큰 대신, 확실하게 몬스터를 " +
        "처리할 수 있는 게 트래퍼만의 강점이 되도록 다른 클래스보다 높게 잡는다. 정수가 아니어도 되며 " +
        "실제로 깎이는 체력에는 반올림 없이 그대로 누적된다(MonsterHealth.Health가 float).")]
    public float netDamage = 1.2f;

    [Tooltip("포획망이 닿는 거리")]
    public float netRange = 2f;

    [Tooltip("포획망이 닿는 부채꼴 각도(도)")]
    public float netAngle = 90f;

    [Tooltip("포획망을 다시 휘두르기까지 걸리는 쿨다운(초)")]
    public float netCooldown = 0.75f;

    [Header("무기 - 마취총 탄약")]
    [Tooltip("거너 클래스를 처음 장착했을 때 함께 지급되는 시작 탄약 수")]
    public int tranquilizerStartingAmmo = 3;

    [Tooltip("마취총 탄약의 최대 소지 개수")]
    public int tranquilizerMaxAmmo = 10;

    [Tooltip("상점에서 '마취총 탄약' 아이템을 구매했을 때 한 번에 충전되는 탄약 수")]
    public int tranquilizerAmmoRefillAmount = 5;

    [Tooltip("마취총(TranquilizerDart)이 날아가는 최대 사거리. 안전한 거리에서 대응할 수 있다는 거너만의 " +
        "확실한 강점이 되도록 다른 무기보다 멀리 잡는다. 다트의 실제 비행 시간은 이 값과 발사 속도(PlayerWeaponController.dartSpeed)로부터 계산된다.")]
    public float tranquilizerRange = 43.2f;

    [Tooltip("마취총 다트가 몬스터에 맞았을 때 주는 데미지(포획망/폭탄/지뢰와 같은 MonsterHealth.Health 단위). 수면 효과와 따로 더해진다. 동물에게는 주지 않는다.")]
    public float tranquilizerDamage = 0.8f;

    [Header("소모품 - 지뢰 (임시값)")]
    [Tooltip("지뢰가 몬스터에게 주는 데미지")]
    public int mineDamage = 2;

    [Tooltip("지뢰에 맞은 몬스터가 스턴되는 시간(초)")]
    public float mineStunDuration = 1.5f;

    [Tooltip("인벤토리에서 지뢰 슬롯을 선택하고 클릭해 설치할 때, 플레이어가 바라보는 방향으로 얼마나 떨어진 위치에 놓을지")]
    public float minePlacementDistance = 1.2f;

    [Tooltip("지뢰가 몬스터를 감지해 발동하는 반경")]
    public float mineTriggerRadius = 0.4f;

    [Header("소모품 - 폭탄 (임시값)")]
    [Tooltip("폭탄이 범위 안의 각 몬스터에게 주는 데미지")]
    public int bombDamage = 3;

    [Tooltip("폭탄에 맞은 몬스터가 스턴되는 시간(초)")]
    public float bombStunDuration = 2f;

    [Tooltip("인벤토리에서 폭탄 슬롯을 선택하고 클릭해 사용했을 때 플레이어 위치를 중심으로 피해를 주는 반경")]
    public float bombRadius = 3f;

    [Tooltip("폭탄 사용 시 피해 범위를 보여주는 화염 연출이 유지되는 시간(초)")]
    public float bombEffectDisplayDuration = 0.45f;

    [Tooltip("화염 스프라이트가 없을 때 대신 쓰는 빨간 원 범위 연출의 색상(알파값이 투명도)")]
    public Color bombEffectColor = new Color(1f, 0f, 0f, 0.5f);

    [Header("인벤토리")]
    [Tooltip("새 게임을 시작할 때의 인벤토리 칸 수. 패시브(인벤토리 칸 +N)를 사면 이번 판 동안 그만큼 늘어난다. " +
        "숫자키는 1~9까지만 있어서 9칸이 넘으면 10번째 칸부터는 키로 고를 수 없다.")]
    [Range(1, 9)]
    public int inventoryBaseSlotCount = 5;

    [Header("소모품 - 디버그 시작 보유량")]
    [Tooltip("디버그용으로 게임 시작 시 기본으로 지급되는 지뢰 개수 (상점 구매 로직 완성 전 테스트용)")]
    public int debugStartingMineCount = 2;

    [Tooltip("디버그용으로 게임 시작 시 기본으로 지급되는 폭탄 개수 (상점 구매 로직 완성 전 테스트용)")]
    public int debugStartingBombCount = 1;

    [Header("상점 아이템 가격")]
    [Tooltip("상인(ShopMerchant) 메뉴에서 파는 상점 아이템 종류별 가격. 새 아이템 종류(ShopItemKind)를 추가하면 여기에 " +
        "한 줄을 더한다. 클래스 해금 가격은 여기가 아니라 위의 scoutUnlockPrice/trapperUnlockPrice/gunnerUnlockPrice로 조정한다.")]
    public List<ShopItemPrice> shopItemPrices = new List<ShopItemPrice>
    {
        new ShopItemPrice { item = ShopItemKind.TranquilizerAmmo, price = 30 },
        new ShopItemPrice { item = ShopItemKind.Mine, price = 40 },
        new ShopItemPrice { item = ShopItemKind.Bomb, price = 70 },
    };

    // 예전에는 한글 이름 문자열로 찾아서, Inspector에서 이름이 조금만 달라져도 가격이 0(공짜)이 됐다 - 종류(enum)로 찾는다.
    [Serializable]
    public class ShopItemPrice
    {
        public ShopItemKind item;
        public int price;
    }

    public int GetShopItemPrice(ShopItemKind item)
    {
        foreach (ShopItemPrice entry in shopItemPrices)
        {
            if (entry.item == item) return entry.price;
        }

        Debug.LogError($"{name}: 상점 아이템 '{item}'의 가격이 shopItemPrices에 없다 - 0으로 팔린다.");
        return 0;
    }

    [Header("패시브 가격 / 최대 구매 횟수")]
    [Tooltip("패시브 강화 상인에게서 파는 패시브(PassiveDefinition)마다 가격과 이번 판 최대 구매 횟수. " +
        "여기 없는 패시브는 상점 목록에 있어도 살 수 없다.")]
    public List<PassivePrice> passivePrices = new List<PassivePrice>();

    [Serializable]
    public class PassivePrice
    {
        public PassiveDefinition passive;
        public int price;
        [Min(0)] public int maxPurchases = 1;
    }

    [Header("상점 - 클래스 제한 안내 (예: 마취총 탄약은 거너만)")]
    [Tooltip("클래스가 맞지 않아 구매가 막혔을 때의 안내 자막을 다시 띄우기까지의 최소 간격(초, 일시정지와 무관한 실제 시간).")]
    [Min(0f)] public float classRequiredNoticeCooldown = 2f;

    [Tooltip("구매가 막혔을 때 보호소의 클래스 선택 문을 강조하는 시간(초, 일시정지와 무관한 실제 시간).")]
    [Min(0f)] public float classDoorHighlightDuration = 1.5f;

    [Tooltip("클래스 선택 문을 강조할 때 섞는 색. 원래 색과 이 색 사이를 부드럽게 오간다.")]
    public Color classDoorHighlightColor = new Color(1f, 0.75f, 0f, 1f);

    [Tooltip("강조 중 1초에 깜빡이는 횟수(원래 색 → 강조 색 → 원래 색이 한 번).")]
    [Min(0.1f)] public float classDoorHighlightPulsesPerSecond = 2f;

    /// <summary>passive의 가격/최대 구매 횟수 항목. 없으면 에러를 남기고 false.</summary>
    public bool TryGetPassivePrice(PassiveDefinition passive, out PassivePrice entry)
    {
        foreach (PassivePrice candidate in passivePrices)
        {
            if (candidate != null && candidate.passive == passive)
            {
                entry = candidate;
                return true;
            }
        }

        Debug.LogError($"{name}: 패시브 '{(passive != null ? passive.name : "null")}'의 가격이 passivePrices에 없다 - 살 수 없다.");
        entry = null;
        return false;
    }

    public int GetClassMaxHealthPercent(PlayerClass playerClass) => playerClass switch
    {
        PlayerClass.Scout => scoutMaxHealthPercent,
        PlayerClass.Trapper => trapperMaxHealthPercent,
        _ => gunnerMaxHealthPercent
    };

    private float GetClassAmbientVisionRangeMultiplier(PlayerClass playerClass) => playerClass switch
    {
        PlayerClass.Scout => scoutAmbientVisionRangePercent / 100f,
        PlayerClass.Trapper => trapperAmbientVisionRangePercent / 100f,
        PlayerClass.Gunner => gunnerAmbientVisionRangePercent / 100f,
        _ => 1f
    };

    private float GetClassFocusedVisionRangeMultiplier(PlayerClass playerClass) => playerClass switch
    {
        PlayerClass.Scout => scoutFocusedVisionRangePercent / 100f,
        PlayerClass.Trapper => trapperFocusedVisionRangePercent / 100f,
        PlayerClass.Gunner => gunnerFocusedVisionRangePercent / 100f,
        _ => 1f
    };

    public float GetClassAmbientVisionRadius(PlayerClass playerClass) => ambientVisionRadius * GetClassAmbientVisionRangeMultiplier(playerClass);

    public float GetClassFocusedVisionRadius(PlayerClass playerClass) => focusedVisionRadius * GetClassFocusedVisionRangeMultiplier(playerClass);

    public float GetClassFocusedVisionAngle(PlayerClass playerClass) => focusedVisionAngle * GetClassFocusedVisionRangeMultiplier(playerClass);

    /// <summary>playerMoveSpeed 대비 클래스별 기본(걷기) 이동속도 배율. 스카우트는 ScoutMoveSpeed(몬스터 추격 속도 기준)를
    /// playerMoveSpeed로 환산한 값을, 트래퍼/거너는 1(기본 이동속도 그대로)을 반환한다.</summary>
    public float GetClassMoveSpeedMultiplier(PlayerClass playerClass) =>
        playerClass == PlayerClass.Scout ? ScoutMoveSpeed / playerMoveSpeed : 1f;

    /// <summary>클래스별 스프린트 추가 가속 배율(각 클래스 자신의 기본 이동속도 대비). 스카우트는 낮게, 트래퍼/거너는 높게 잡아서
    /// "스카우트는 평소에 살짝 빠르지만 위기 시 폭발적으로 빨라지지 못하고, 트래퍼/거너는 평소엔 느리지만 위기 시 폭발적으로
    /// 가속하는" 구조를 만든다.</summary>
    public float GetClassSprintSpeedMultiplier(PlayerClass playerClass) =>
        playerClass == PlayerClass.Scout ? scoutSprintSpeedMultiplier : trapperGunnerSprintSpeedMultiplier;

    public float GetClassStaminaDrainMultiplier(PlayerClass playerClass) =>
        playerClass == PlayerClass.Scout ? scoutStaminaDrainMultiplier : 1f;

    public int GetClassUnlockPrice(PlayerClass playerClass) => playerClass switch
    {
        PlayerClass.Scout => scoutUnlockPrice,
        PlayerClass.Trapper => trapperUnlockPrice,
        PlayerClass.Gunner => gunnerUnlockPrice,
        _ => 0
    };
}
