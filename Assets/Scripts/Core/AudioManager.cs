using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// 게임 전역 효과음/배경음을 재생하는 싱글턴. 클립 필드를 비워두면 임시 비프음을
/// 절차적으로 생성해 재생하므로, 나중에 Inspector에 실제 오디오 파일을 끼워 넣기만
/// 하면 바로 교체된다.
///
/// 모든 소리는 카테고리별 AudioMixerGroup(SFX / UI / BGM / BGM 아래 Chase)을 거친다. 카테고리 전체의
/// 크기는 Assets/Audio/Mixer/GameAudioMixer.mixer의 그룹 볼륨으로, 원본 파일마다 녹음 레벨이 달라서
/// 생기는 차이는 아래의 클립별 볼륨(0~1)으로 보정한다. 효과음 클립별 볼륨 기본값은 각 파일의 실측 음량
/// (50ms 단위 최대 RMS)이 같은 수준(약 -19dBFS)이 되도록 계산한 값이다.
/// 플레이어가 설정 창에서 고른 소리 크기(GameVolume, 배경음·효과음)는 믹서의 노출 파라미터(BGMVolume / SFXVolume·UIVolume)에
/// "믹서에 저장된 원래 값 + 크기의 dB"로 적용한다 - 크기 100%면 원래 믹서 값 그대로다.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("믹서 그룹")]
    [SerializeField] private AudioMixerGroup sfxGroup;
    [SerializeField] private AudioMixerGroup uiGroup;
    [SerializeField] private AudioMixerGroup musicGroup;
    [SerializeField] private AudioMixerGroup chaseGroup;

    [Header("효과음 (비워두면 임시 비프음 자동 생성)")]
    [SerializeField] private AudioClip pickupClip;
    [SerializeField] private AudioClip hitClip;
    [SerializeField] private AudioClip netSwingClip;
    [SerializeField] private AudioClip tranquilizerShotClip;
    [SerializeField] private AudioClip monsterChaseClip;
    [SerializeField] private AudioClip daySuccessClip;
    [SerializeField] private AudioClip dayFailClip;

    [Header("타격 손맛 효과음 (HitFeel, Kenney CC0. 비워두면 소리 없이 넘어간다)")]
    [SerializeField] private AudioClip dartHitClip;
    [SerializeField] private AudioClip netHitClip;
    [SerializeField] private AudioClip bombExplosionClip;
    [SerializeField] private AudioClip monsterDownClip;
    [SerializeField] private AudioClip rhinoWallClip;

    [Header("순간 효과음 (Logs/SoundCheck에서 고른 소리. 비워두면 소리 없이 넘어간다. SoundEvents.Emit에는 연결하지 않는다)")]
    [SerializeField] private AudioClip rhinoChargeClip;
    [Tooltip("호저 가시 준비(가시 떠는 소리). 호저가 자기 AudioSource로 앞 무음을 자르지 않고 재생하고, 소리 속 시각(GameBalanceConfig.porcupineShotTimes)마다 가시를 한 발씩 쏜다.")]
    [SerializeField] private AudioClip porcupineRattleClip;
    [SerializeField] private AudioClip mineExplosionClip;
    [SerializeField] private AudioClip wolfAttackClip;
    [SerializeField] private AudioClip soundReactiveAttackClip;
    [SerializeField] private AudioClip batAttackClip;
    [Tooltip("아래부터는 UI 그룹으로 나간다: 동물 맡기기, 체력 0, 가방 가득 참, 타이틀 버튼, 카드 닫기, 도감 열기·넘기기, 마을 시간대 바뀜.")]
    [SerializeField] private AudioClip animalDeliverClip;
    [SerializeField] private AudioClip playerDeathClip;
    [SerializeField] private AudioClip inventoryFullClip;
    [SerializeField] private AudioClip titleButtonClip;
    [SerializeField] private AudioClip cardCloseClip;
    [SerializeField] private AudioClip bestiaryPageClip;
    [SerializeField] private AudioClip villagePhaseClip;

    [Header("발소리 (바닥 타일마다 다른 소리. 목록에 없는 바닥은 기본 = 풀)")]
    [SerializeField] private AudioClip walkFootstepClip;
    [SerializeField] private AudioClip runFootstepClip;
    [SerializeField, Range(0f, 1f)] private float walkFootstepVolume = 0.89f;
    [SerializeField, Range(0f, 1f)] private float runFootstepVolume = 0.91f;
    [Tooltip("플레이어 발밑 칸의 타일이 tiles에 있으면 그 바닥의 소리를 쓴다. 여러 타일맵이 겹치면 가장 위에 그려지는 타일맵의 타일을 본다.")]
    [SerializeField] private FootstepSurface[] footstepSurfaces;

    [Header("배경음 (비워두면 임시 루프 자동 생성)")]
    [SerializeField] private AudioClip truckMusicClip;
    [SerializeField] private AudioClip villageMusicClip;

    [Header("클립별 볼륨 보정 (원본 파일 음량 차이 보정용)")]
    [SerializeField, Range(0f, 1f)] private float pickupVolume = 1f; // handleSmallLeather 파일을 +9.1dB 키워 볼륨 1에서 약 -19dB
    [SerializeField, Range(0f, 1f)] private float hitVolume = 1f;
    [SerializeField, Range(0f, 1f)] private float netSwingVolume = 0.49f;
    [SerializeField, Range(0f, 1f)] private float tranquilizerShotVolume = 0.9f;
    [SerializeField, Range(0f, 1f)] private float monsterChaseVolume = 0.56f;
    [SerializeField, Range(0f, 1f)] private float daySuccessVolume = 0.4f;
    [SerializeField, Range(0f, 1f)] private float dayFailVolume = 0.19f;
    [Tooltip("타격 효과음 볼륨. 원본 평균 음량을 재서 마취총 발사음·피격음과 비슷하게 맞춘 값이다(폭발·코뿔소는 조금 크게). 다트·포획망 명중은 50ms 최대 RMS(채널 평균) 약 -19dB로 맞췄다.")]
    [SerializeField, Range(0f, 1f)] private float dartHitVolume = 0.33f;
    [SerializeField, Range(0f, 1f)] private float netHitVolume = 0.41f;
    [SerializeField, Range(0f, 1f)] private float bombExplosionVolume = 0.38f;
    [SerializeField, Range(0f, 1f)] private float monsterDownVolume = 0.30f;
    [SerializeField, Range(0f, 1f)] private float rhinoWallVolume = 0.48f;
    [Tooltip("순간 효과음 볼륨. 각 파일의 50ms 최대 RMS(채널 평균)가 약 -19dBFS가 되도록 계산한 값이다(1이면 파일 자체를 키워 맞췄다).")]
    [SerializeField, Range(0f, 1f)] private float rhinoChargeVolume = 0.83f;
    [SerializeField, Range(0f, 1f)] private float porcupineRattleVolume = 0.40f;
    [SerializeField, Range(0f, 1f)] private float mineExplosionVolume = 0.33f;
    [SerializeField, Range(0f, 1f)] private float wolfAttackVolume = 0.36f;
    [SerializeField, Range(0f, 1f)] private float soundReactiveAttackVolume = 0.54f;
    [SerializeField, Range(0f, 1f)] private float batAttackVolume = 0.41f;
    [SerializeField, Range(0f, 1f)] private float animalDeliverVolume = 0.23f;
    [SerializeField, Range(0f, 1f)] private float playerDeathVolume = 0.45f;
    [SerializeField, Range(0f, 1f)] private float inventoryFullVolume = 0.61f;
    [SerializeField, Range(0f, 1f)] private float titleButtonVolume = 0.82f;
    [SerializeField, Range(0f, 1f)] private float cardCloseVolume = 0.47f;
    [SerializeField, Range(0f, 1f)] private float bestiaryPageVolume = 1f;
    [SerializeField, Range(0f, 1f)] private float villagePhaseVolume = 0.60f;
    [Tooltip("cozy ambient는 RMS 측정치로는 마을 배경음과 비슷하지만 실제로 들으면 훨씬 크게 들린다. 귀로 맞췄던 원래 비율(마을 배경음의 0.4배)을 유지한다.")]
    [SerializeField, Range(0f, 1f)] private float truckMusicVolume = 0.33f;
    [SerializeField, Range(0f, 1f)] private float villageMusicVolume = 0.83f;

    [Header("몬스터 추격음 (몬스터마다 따로 재생되고, 여러 마리면 겹쳐서 들린다)")]
    [Tooltip("한 몬스터가 추격을 멈춘 뒤 이 시간(초) 안에 같은 몬스터가 다시 추격하면, 그 몬스터의 추격음을 처음부터 다시 틀지 않고 그대로 이어간다.")]
    [SerializeField, Min(0f)] private float chaseReleaseDelay = 1.5f;
    [Tooltip("추격이 완전히 끝났을 때 추격음이 페이드아웃되는 시간(초).")]
    [SerializeField, Min(0f)] private float chaseFadeOutDuration = 1f;
    [Tooltip("페이드아웃 도중 추격이 다시 시작됐거나, 겹친 추격음 개수가 바뀌어 볼륨이 조정될 때 목표 볼륨까지 걸리는 시간(초).")]
    [SerializeField, Min(0f)] private float chaseFadeInDuration = 0.3f;
    [Tooltip("추격음이 N개 겹칠 때 각각의 볼륨에 N^(-이 값)을 곱한다. 0이면 낮추지 않고, 0.5면 몇 개가 겹쳐도 전체 에너지가 하나일 때와 비슷하게 유지된다.")]
    [SerializeField, Range(0f, 1f)] private float chaseLayerVolumeFalloff = 0.35f;
    [Tooltip("체크하면 추격하는 동안 추격음을 반복 재생한다. 지금 클립(alert stinger)은 한 번 울리고 잦아드는 소리라 꺼두고, 반복 가능한 추격용 트랙으로 바꾸면 켠다.")]
    [SerializeField] private bool loopChaseClip;

    [Header("효과음 반응 속도")]
    [Tooltip("체크하면 효과음/UI음/추격음 파일 앞부분의 무음을 잘라낸 복사본으로 재생해서, 키를 누른 순간 바로 소리가 난다. " +
        "원본 파일과 볼륨은 그대로다. 배경음과 구간 재생(PlaySfxSegment)에는 적용하지 않는다.")]
    [SerializeField] private bool trimLeadingSilence = true;
    [Tooltip("그 클립의 최대 음량 대비 이 비율보다 작은 앞부분을 무음으로 본다. 올릴수록 더 많이 잘린다(소리의 시작이 뭉개질 수 있다).")]
    [SerializeField, Range(0f, 0.3f)] private float leadingSilenceThreshold = 0.02f;
    [Tooltip("소리가 시작되는 지점보다 이 시간(초)만큼 앞에서 자른다 - 시작음이 툭 끊겨 들리지 않게 남기는 여유분.")]
    [SerializeField, Min(0f)] private float leadingSilencePreRoll = 0.005f;

    // 설정 창 소리 크기를 적용하는 믹서 노출 파라미터(GameAudioMixer.mixer). 추격음(Chase)은 BGM 그룹 아래라 배경음 크기를 따른다.
    public const string MusicVolumeParam = "BGMVolume";
    public const string SfxVolumeParam = "SFXVolume";
    public const string UiVolumeParam = "UIVolume";

    // 믹서에 저장된 원래 그룹 볼륨(dB). 처음 적용하기 전에 한 번 읽어 둔다 - 그 뒤로는 SetFloat 값이 읽히므로.
    private static readonly Dictionary<string, float> mixerBaseDecibels = new Dictionary<string, float>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetMixerBase() => mixerBaseDecibels.Clear();

    /// <summary>소리가 나가는 믹서(GameAudioMixer). 그룹이 비어 있으면 null.</summary>
    public AudioMixer Mixer => musicGroup != null ? musicGroup.audioMixer : sfxGroup != null ? sfxGroup.audioMixer : uiGroup != null ? uiGroup.audioMixer : null;

    /// <summary>믹서에 저장된 원래 볼륨(dB). 아직 읽지 못했으면 false.</summary>
    public static bool TryGetMixerBaseDecibels(string param, out float db) => mixerBaseDecibels.TryGetValue(param, out db);

    private AudioSource sfxSource;
    private AudioSource segmentSource;
    private AudioSource uiSource;
    private AudioSource musicSource;
    private string currentMusicScene;
    private float segmentStopTimer = -1f;

    // 원본 클립 -> 앞부분 무음을 잘라낸 클립. 잘라낼 게 없으면 원본 자신을 담아 다시 계산하지 않는다.
    private readonly Dictionary<AudioClip, AudioClip> trimmedClips = new Dictionary<AudioClip, AudioClip>();

    // 몬스터 한 마리의 추격음 상태. 같은 몬스터의 끊김/재추격 판정은 이 안에서만 하므로,
    // 서로 다른 몬스터의 추격음은 서로를 막지 않고 각자 겹쳐서 재생된다.
    private class ChaseVoice
    {
        public AudioSource Source;
        public bool Chasing;
        public float ReleaseTimer;
    }

    private readonly Dictionary<Object, ChaseVoice> chaseVoices = new Dictionary<Object, ChaseVoice>();
    private readonly List<Object> chaseVoiceKeys = new List<Object>();
    private readonly Stack<AudioSource> idleChaseSources = new Stack<AudioSource>();

    /// <summary>바닥 한 종류의 발소리. tiles 중 하나가 플레이어 발밑에 있으면 이 소리를 쓴다.</summary>
    [System.Serializable]
    public class FootstepSurface
    {
        public string label;
        public TileBase[] tiles;
        public AudioClip walkClip;
        [Range(0f, 1f)] public float walkVolume = 1f;
        public AudioClip runClip;
        [Range(0f, 1f)] public float runVolume = 1f;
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

        sfxSource = CreateSource(sfxGroup, false);
        segmentSource = CreateSource(sfxGroup, false);
        uiSource = CreateSource(uiGroup, false);
        musicSource = CreateSource(musicGroup, true);

        EnsurePlaceholderClips();

        // 처음 재생하는 순간에 자르느라 한 박자 늦지 않게, 이미 아는 클립은 미리 잘라둔다.
        foreach (AudioClip clip in new[] { pickupClip, hitClip, netSwingClip, tranquilizerShotClip, monsterChaseClip, daySuccessClip, dayFailClip,
                                            dartHitClip, netHitClip, bombExplosionClip, monsterDownClip, rhinoWallClip,
                                            rhinoChargeClip, mineExplosionClip, wolfAttackClip, soundReactiveAttackClip, batAttackClip,
                                            animalDeliverClip, playerDeathClip, inventoryFullClip, titleButtonClip, cardCloseClip, bestiaryPageClip, villagePhaseClip,
                                            walkFootstepClip, runFootstepClip })
        {
            if (clip == null) continue;
            GetTrimmedClip(clip);
        }
    }

    private AudioSource CreateSource(AudioMixerGroup group, bool loop)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.outputAudioMixerGroup = group;
        return source;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
        GameVolume.Changed += ApplyVolumes;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        GameVolume.Changed -= ApplyVolumes;
    }

    private void Start()
    {
        // 믹서 SetFloat은 Awake에서는 적용되지 않는 경우가 있어 Start에서 처음 적용한다.
        ApplyVolumes();
        PlayMusicForScene(SceneManager.GetActiveScene().name);
    }

    /// <summary>GameVolume(배경음·효과음 크기)을 믹서에 적용한다. 크기가 바뀔 때마다 GameVolume.Changed로 다시 불린다.</summary>
    public void ApplyVolumes()
    {
        if (Instance != this) return;
        AudioMixer mixer = Mixer;
        if (mixer == null) return;
        SetMixerVolume(mixer, MusicVolumeParam, GameVolume.Music);
        SetMixerVolume(mixer, SfxVolumeParam, GameVolume.Sfx);
        SetMixerVolume(mixer, UiVolumeParam, GameVolume.Sfx);
    }

    private static void SetMixerVolume(AudioMixer mixer, string param, float linear)
    {
        if (!mixerBaseDecibels.TryGetValue(param, out float baseDb))
        {
            if (!mixer.GetFloat(param, out baseDb))
            {
                Debug.LogWarning($"AudioManager: 믹서에 노출 파라미터 {param}이 없어 소리 크기를 적용하지 못했다.");
                return;
            }
            mixerBaseDecibels[param] = baseDb;
        }
        // 0%면 원래 값과 상관없이 끈다(-80dB). 원래 값이 +3dB인 그룹에 -80을 더하면 -77dB로 아주 작게 남는다.
        float db = linear <= 0.0001f ? GameVolume.MinDecibels : Mathf.Max(GameVolume.MinDecibels, baseDb + GameVolume.ToDecibels(linear));
        mixer.SetFloat(param, db);
    }

    private void Update()
    {
        UpdateChaseMusic();
        UpdateSfxSegment();
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayMusicForScene(scene.name);
    }

    private void PlayMusicForScene(string sceneName)
    {
        if (sceneName == currentMusicScene) return;
        currentMusicScene = sceneName;

        // 셸터 씬은 우선 마을 배경음을 그대로 재생한다. 트럭 씬은 예전처럼
        // 자기 전용 트랙(truckMusicClip)을 그대로 쓴다.
        (AudioClip track, float volume) = sceneName switch
        {
            "TruckScene" => (truckMusicClip, truckMusicVolume),
            "VillageScene" or "ShelterScene" => (villageMusicClip, villageMusicVolume),
            _ => (null, 0f)
        };

        if (track == null)
        {
            musicSource.Stop();
            return;
        }

        musicSource.clip = track;
        musicSource.volume = volume;
        musicSource.Play();
    }

    public void PlayPickup() => PlaySfx(pickupClip, pickupVolume);
    public void PlayHit() => PlaySfx(hitClip, hitVolume);
    public void PlayNetSwing() => PlaySfx(netSwingClip, netSwingVolume);
    public void PlayTranquilizerShot() => PlaySfx(tranquilizerShotClip, tranquilizerShotVolume);
    public void PlayDaySuccess() => PlayUi(daySuccessClip, daySuccessVolume);
    public void PlayDayFail() => PlayUi(dayFailClip, dayFailVolume);
    // 타격 손맛(HitFeel). SoundEvents.Emit에는 연결하지 않는다 - 소리반응형 몬스터가 이 소리에 반응하지 않는다.
    public void PlayDartHit() => PlaySfx(dartHitClip, dartHitVolume);
    public void PlayNetHit() => PlaySfx(netHitClip, netHitVolume);
    public void PlayBombExplosion() => PlaySfx(bombExplosionClip, bombExplosionVolume);
    public void PlayMonsterDown() => PlaySfx(monsterDownClip, monsterDownVolume);
    public void PlayRhinoWall() => PlaySfx(rhinoWallClip, rhinoWallVolume);

    // 순간 효과음. 모두 SFX·UI 그룹을 거쳐 설정 창의 효과음 크기를 따른다. SoundEvents.Emit에는 연결하지 않는다 - 소리반응형 몬스터는 이 소리를 듣지 않는다.
    public void PlayRhinoCharge() => PlaySfx(rhinoChargeClip, rhinoChargeVolume);
    public void PlayMineExplosion() => PlaySfx(mineExplosionClip, mineExplosionVolume);
    public void PlayWolfAttack() => PlaySfx(wolfAttackClip, wolfAttackVolume);
    public void PlaySoundReactiveAttack() => PlaySfx(soundReactiveAttackClip, soundReactiveAttackVolume);
    public void PlayBatAttack() => PlaySfx(batAttackClip, batAttackVolume);
    public void PlayAnimalDeliver() => PlayUi(animalDeliverClip, animalDeliverVolume);
    /// <summary>체력 0으로 쓰러질 때(GameManager.HandlePlayerDown). 목표 미달·트럭 포기 게임 오버는 그대로 PlayDayFail.</summary>
    public void PlayPlayerDeath() => PlayUi(playerDeathClip, playerDeathVolume);
    public void PlayInventoryFull() => PlayUi(inventoryFullClip, inventoryFullVolume);
    public void PlayTitleButton() => PlayUi(titleButtonClip, titleButtonVolume);
    public void PlayCardClose() => PlayUi(cardCloseClip, cardCloseVolume);
    public void PlayBestiaryPage() => PlayUi(bestiaryPageClip, bestiaryPageVolume);
    public void PlayVillagePhase() => PlayUi(villagePhaseClip, villagePhaseVolume);

    /// <summary>호저 가시 준비 소리를 그 호저의 AudioSource로 재생한다(SFX 그룹, 2D - 다른 효과음과 같다). 예고를 접을 때 호저가 Stop으로
    /// 끊을 수 있게 공용 소스(PlayOneShot) 대신 호저 자기 소스를 쓰고, 가시 쏘는 시각이 파일 속 시각과 맞도록 앞 무음을 자르지 않는다.</summary>
    public bool PlayPorcupineRattle(AudioSource source)
    {
        if (source == null || porcupineRattleClip == null) return false;
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.outputAudioMixerGroup = sfxGroup;
        source.clip = porcupineRattleClip;
        source.volume = porcupineRattleVolume;
        source.Play();
        return true;
    }

    /// <summary>플레이어 발소리 한 번. 발밑 타일로 바닥을 고르고(FootstepSurfaceAt), 그 바닥의 걷기·달리기 소리를 낸다. 모르는 바닥이면 기본(풀) 소리.</summary>
    public void PlayFootstep(Vector2 feet, bool running)
    {
        FootstepSurface surface = FootstepSurfaceAt(feet);
        AudioClip clip = running ? runFootstepClip : walkFootstepClip;
        float volume = running ? runFootstepVolume : walkFootstepVolume;
        AudioClip surfaceClip = surface == null ? null : running ? surface.runClip : surface.walkClip;
        if (surfaceClip != null)
        {
            clip = surfaceClip;
            volume = running ? surface.runVolume : surface.walkVolume;
        }
        PlaySfx(clip, volume);
    }

    /// <summary>그 자리의 바닥 종류. 그 칸에 footstepSurfaces의 타일이 깔린 타일맵 가운데 가장 위에 그려지는(정렬 레이어 → 정렬 순서) 것의 바닥을 고른다.
    /// 아는 타일이 없으면 null(= 기본 풀 소리). 마을 방·길 타일맵은 Day마다 새로 만들어지므로 그때그때 찾는다.</summary>
    public FootstepSurface FootstepSurfaceAt(Vector2 position)
    {
        if (footstepSurfaces == null || footstepSurfaces.Length == 0) return null;
        FootstepSurface best = null;
        int bestLayer = int.MinValue, bestOrder = int.MinValue;
        foreach (Tilemap tilemap in FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
        {
            if (!tilemap.isActiveAndEnabled) continue;
            TileBase tile = tilemap.GetTile(tilemap.WorldToCell(position));
            FootstepSurface surface = tile != null ? SurfaceOf(tile) : null;
            if (surface == null) continue;
            TilemapRenderer tilemapRenderer = tilemap.GetComponent<TilemapRenderer>();
            int layer = tilemapRenderer != null ? SortingLayer.GetLayerValueFromID(tilemapRenderer.sortingLayerID) : 0;
            int order = tilemapRenderer != null ? tilemapRenderer.sortingOrder : 0;
            if (best != null && (layer < bestLayer || (layer == bestLayer && order <= bestOrder))) continue;
            best = surface;
            bestLayer = layer;
            bestOrder = order;
        }
        return best;
    }

    private FootstepSurface SurfaceOf(TileBase tile)
    {
        foreach (FootstepSurface surface in footstepSurfaces)
        {
            if (surface?.tiles == null) continue;
            foreach (TileBase t in surface.tiles)
                if (t == tile) return surface;
        }
        return null;
    }

    /// <summary>동물별 개별 픽업음처럼, 미리 정의된 슬롯이 없는 임의의 클립을 재생할 때 사용.</summary>
    public void PlaySfx(AudioClip clip, float volume = 1f)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(GetTrimmedClip(clip), volume);
    }

    private void PlayUi(AudioClip clip, float volume)
    {
        if (clip == null || uiSource == null) return;
        uiSource.PlayOneShot(GetTrimmedClip(clip), volume);
    }

    /// <summary>
    /// 파일 전체가 아니라 [startTime, endTime) 구간만 잘라서 재생한다. PlayOneShot은
    /// AudioSource.time으로 시작 지점을 지정할 수 없어서, 대신 segmentSource의 clip을 직접
    /// 지정해 재생한 뒤 구간 길이만큼 뒤에 Stop()한다. 정지 시점은 unscaled 시간으로 잰다 - Invoke는
    /// timeScale을 따라서, ESC 일시정지 중에는 Stop이 미뤄진 채 클립이 구간을 넘어 끝까지 재생됐다. sfxSource를 같이 쓰면
    /// 여기서 바꾼 volume이 이후의 PlayOneShot에도 곱해져서 전용 소스를 따로 둔다.
    /// </summary>
    public void PlaySfxSegment(AudioClip clip, float startTime, float endTime, float volume = 1f)
    {
        if (clip == null || segmentSource == null) return;

        segmentSource.clip = clip;
        segmentSource.volume = volume;
        segmentSource.time = Mathf.Clamp(startTime, 0f, clip.length);
        segmentSource.Play();

        segmentStopTimer = Mathf.Max(0f, endTime - startTime);
    }

    private void UpdateSfxSegment()
    {
        if (segmentStopTimer < 0f) return;

        segmentStopTimer -= Time.unscaledDeltaTime;
        if (segmentStopTimer > 0f) return;

        segmentStopTimer = -1f;
        segmentSource.Stop();
    }

    /// <summary>
    /// 몬스터가 매 프레임 자기가 추격 중인지 알린다(상태가 바뀔 때만이 아니라 계속 불러도 된다).
    /// 추격음은 몬스터마다 따로 재생된다. 한 몬스터의 추격이 끊긴 상태가 chaseReleaseDelay 동안
    /// 이어져야 그 몬스터의 추격음만 페이드아웃되고, 그 전에(또는 페이드아웃 도중에) 같은 몬스터가
    /// 다시 추격하면 처음부터 다시 틀지 않고 이어간다. 다른 몬스터의 추격은 이 판정에 영향을 주지 않는다.
    /// </summary>
    /// <param name="chaseClip">이 몬스터 전용 추격음. 비워두면 monsterChaseClip을 쓴다.</param>
    public void SetChasing(Object chaser, bool chasing, AudioClip chaseClip = null)
    {
        if (chaser == null) return;

        if (chaseVoices.TryGetValue(chaser, out ChaseVoice voice))
        {
            // 유예 시간/페이드아웃 도중의 재추격도 여기서 이어진다. 클립이 이미 끝까지 재생됐어도
            // (loopChaseClip 꺼짐) 이 몬스터의 추격 구간이 끝나기 전까지는 다시 틀지 않는다.
            voice.Chasing = chasing;
            if (chasing) voice.ReleaseTimer = 0f;
            return;
        }

        if (!chasing) return;

        AudioClip clip = chaseClip != null ? chaseClip : monsterChaseClip;
        AudioSource source = idleChaseSources.Count > 0 ? idleChaseSources.Pop() : CreateSource(chaseGroup, false);
        chaseVoices.Add(chaser, new ChaseVoice { Source = source, Chasing = true });

        if (clip == null) return;
        source.clip = GetTrimmedClip(clip);
        source.loop = loopChaseClip;
        source.volume = monsterChaseVolume * ChaseLayerScale(ActiveChaseVoiceCount());
        source.Play();
    }

    private void UpdateChaseMusic()
    {
        if (chaseVoices.Count == 0) return;

        // 일시정지(timeScale 0) 중에도 페이드가 멈추지 않게 unscaled 시간을 쓴다.
        float dt = Time.unscaledDeltaTime;

        chaseVoiceKeys.Clear();
        chaseVoiceKeys.AddRange(chaseVoices.Keys);

        foreach (Object chaser in chaseVoiceKeys)
        {
            ChaseVoice voice = chaseVoices[chaser];

            // SetChasing(false)를 부르지 못하고 파괴된 몬스터는 Unity의 == null 판정으로 걸러낸다.
            if (chaser == null) voice.Chasing = false;

            if (voice.Chasing) voice.ReleaseTimer = 0f;
            else voice.ReleaseTimer += dt;
        }

        float layeredVolume = monsterChaseVolume * ChaseLayerScale(ActiveChaseVoiceCount());

        foreach (Object chaser in chaseVoiceKeys)
        {
            ChaseVoice voice = chaseVoices[chaser];
            AudioSource source = voice.Source;

            if (voice.ReleaseTimer < chaseReleaseDelay)
            {
                if (source.isPlaying) source.volume = MoveChaseVolume(source.volume, layeredVolume, chaseFadeInDuration, dt);
                continue;
            }

            if (source.isPlaying)
            {
                source.volume = MoveChaseVolume(source.volume, 0f, chaseFadeOutDuration, dt);
                if (source.volume > 0f) continue;
                source.Stop();
            }

            chaseVoices.Remove(chaser);
            idleChaseSources.Push(source);
        }
    }

    // 페이드아웃 단계에 들어가지 않은(추격 중이거나 유예 시간 안인) 추격음 개수.
    private int ActiveChaseVoiceCount()
    {
        int count = 0;
        foreach (ChaseVoice voice in chaseVoices.Values)
        {
            if (voice.ReleaseTimer < chaseReleaseDelay) count++;
        }
        return count;
    }

    private float ChaseLayerScale(int activeCount) => Mathf.Pow(Mathf.Max(1, activeCount), -chaseLayerVolumeFalloff);

    private float MoveChaseVolume(float current, float target, float duration, float dt)
    {
        if (duration <= 0f || monsterChaseVolume <= 0f) return target;
        return Mathf.MoveTowards(current, target, monsterChaseVolume * dt / duration);
    }

    private AudioClip GetTrimmedClip(AudioClip clip)
    {
        if (!trimLeadingSilence || clip == null) return clip;
        if (trimmedClips.TryGetValue(clip, out AudioClip cached)) return cached;

        // 샘플을 읽으려면 데이터가 메모리에 올라와 있어야 한다(Load Type: Decompress On Load). 아직 로드 중이면
        // 이번만 원본으로 재생하고 캐시하지 않아, 다음 재생 때 다시 시도한다.
        if (clip.loadState != AudioDataLoadState.Loaded) clip.LoadAudioData();
        if (clip.loadState != AudioDataLoadState.Loaded) return clip;

        AudioClip trimmed = BuildTrimmedClip(clip);
        trimmedClips[clip] = trimmed;
        return trimmed;
    }

    private AudioClip BuildTrimmedClip(AudioClip clip)
    {
        int channels = clip.channels;
        float[] data = new float[clip.samples * channels];
        if (!clip.GetData(data, 0)) return clip;

        float peak = 0f;
        for (int i = 0; i < data.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
        if (peak <= 0f) return clip;

        float threshold = peak * leadingSilenceThreshold;
        int firstFrame = 0;
        for (int i = 0; i < data.Length; i++)
        {
            if (Mathf.Abs(data[i]) >= threshold)
            {
                firstFrame = i / channels;
                break;
            }
        }

        int startFrame = Mathf.Max(0, firstFrame - Mathf.RoundToInt(leadingSilencePreRoll * clip.frequency));
        if (startFrame < clip.frequency * 0.005f) return clip; // 5ms도 안 되면 잘라봐야 체감 차이가 없다.

        int frameCount = clip.samples - startFrame;
        float[] trimmedData = new float[frameCount * channels];
        System.Array.Copy(data, startFrame * channels, trimmedData, 0, trimmedData.Length);

        AudioClip trimmed = AudioClip.Create(clip.name + "_Trimmed", frameCount, channels, clip.frequency, false);
        trimmed.SetData(trimmedData, 0);
        return trimmed;
    }

    private void EnsurePlaceholderClips()
    {
        if (pickupClip == null)
            pickupClip = BuildClip("Placeholder_Pickup", new[] { new ToneSegment(600f, 1000f, 0.12f) }, Waveform.Sine, 0.5f);

        if (hitClip == null)
            hitClip = BuildClip("Placeholder_Hit", new[] { new ToneSegment(220f, 110f, 0.25f) }, Waveform.Square, 0.55f);

        if (netSwingClip == null)
            netSwingClip = BuildClip("Placeholder_NetSwing", new[] { new ToneSegment(400f, 400f, 0.16f) }, Waveform.Noise, 0.35f);

        if (tranquilizerShotClip == null)
            tranquilizerShotClip = BuildClip("Placeholder_TranquilizerShot", new[] { new ToneSegment(1200f, 300f, 0.15f) }, Waveform.Triangle, 0.5f);

        if (monsterChaseClip == null)
        {
            monsterChaseClip = BuildClip("Placeholder_MonsterChase", new[]
            {
                new ToneSegment(150f, 90f, 0.3f),
                new ToneSegment(90f, 55f, 0.3f)
            }, Waveform.Triangle, 0.55f);
        }

        if (daySuccessClip == null)
        {
            daySuccessClip = BuildClip("Placeholder_DaySuccess", new[]
            {
                new ToneSegment(523.25f, 0.15f),
                new ToneSegment(659.25f, 0.15f),
                new ToneSegment(783.99f, 0.25f)
            }, Waveform.Sine, 0.5f);
        }

        if (dayFailClip == null)
        {
            dayFailClip = BuildClip("Placeholder_DayFail", new[]
            {
                new ToneSegment(440f, 0.2f),
                new ToneSegment(349.23f, 0.2f),
                new ToneSegment(261.63f, 0.35f)
            }, Waveform.Triangle, 0.5f);
        }

        if (truckMusicClip == null)
        {
            truckMusicClip = BuildClip("Placeholder_TruckMusic", new[]
            {
                new ToneSegment(261.63f, 1f),
                new ToneSegment(329.63f, 1f),
                new ToneSegment(392.00f, 1f),
                new ToneSegment(329.63f, 1f)
            }, Waveform.Sine, 0.15f);
        }

        if (villageMusicClip == null)
        {
            villageMusicClip = BuildClip("Placeholder_VillageMusic", new[]
            {
                new ToneSegment(110f, 0.5f),
                new ToneSegment(116.54f, 0.5f),
                new ToneSegment(110f, 0.5f),
                new ToneSegment(103.83f, 0.5f)
            }, Waveform.Triangle, 0.16f);
        }
    }

    private enum Waveform { Sine, Square, Triangle, Noise }

    private struct ToneSegment
    {
        public readonly float StartFreq;
        public readonly float EndFreq;
        public readonly float Duration;

        public ToneSegment(float freq, float duration)
        {
            StartFreq = freq;
            EndFreq = freq;
            Duration = duration;
        }

        public ToneSegment(float startFreq, float endFreq, float duration)
        {
            StartFreq = startFreq;
            EndFreq = endFreq;
            Duration = duration;
        }
    }

    private static AudioClip BuildClip(string clipName, ToneSegment[] segments, Waveform waveform, float volume)
    {
        const int sampleRate = 44100;
        const float edgeFadeSeconds = 0.01f;

        int totalSamples = 0;
        foreach (ToneSegment segment in segments)
        {
            totalSamples += Mathf.Max(1, Mathf.CeilToInt(segment.Duration * sampleRate));
        }

        float[] data = new float[totalSamples];
        int writeIndex = 0;
        int edgeFadeSamples = Mathf.Max(1, Mathf.RoundToInt(edgeFadeSeconds * sampleRate));

        foreach (ToneSegment segment in segments)
        {
            int segmentSamples = Mathf.Max(1, Mathf.CeilToInt(segment.Duration * sampleRate));
            double phase = 0.0;

            for (int i = 0; i < segmentSamples; i++)
            {
                float t = segmentSamples <= 1 ? 0f : i / (float)(segmentSamples - 1);
                float frequency = Mathf.Lerp(segment.StartFreq, segment.EndFreq, t);
                phase += 2.0 * System.Math.PI * frequency / sampleRate;

                float raw;
                switch (waveform)
                {
                    case Waveform.Square:
                        raw = Mathf.Sin((float)phase) >= 0f ? 1f : -1f;
                        break;
                    case Waveform.Triangle:
                        raw = Mathf.Asin(Mathf.Sin((float)phase)) * (2f / Mathf.PI);
                        break;
                    case Waveform.Noise:
                        raw = Random.Range(-1f, 1f);
                        break;
                    default:
                        raw = Mathf.Sin((float)phase);
                        break;
                }

                float fadeIn = Mathf.Clamp01(i / (float)edgeFadeSamples);
                float fadeOut = Mathf.Clamp01((segmentSamples - 1 - i) / (float)edgeFadeSamples);
                float envelope = Mathf.Min(fadeIn, fadeOut);

                data[writeIndex] = raw * volume * envelope;
                writeIndex++;
            }
        }

        AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
