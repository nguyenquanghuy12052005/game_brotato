using UnityEngine;
using UnityEngine.InputSystem;

// Ba chế độ mục tiêu trong sân thử Súng: bia thường, bia Boss tĩnh và Boss có AI tấn công.
internal enum PracticeTargetMode { Dummies, BossDummy, AttackingBoss }

// Quản lý toàn bộ sân thử kỹ năng Súng (GunSkillTest) và làm cầu nối điều khiển hệ thống Súng trong chế độ tích hợp (BalancingTest).
// Gắn lên GameObject điều phối chính trong scene GunSkillTest hoặc được CharacterProgressionTest nạp khi chọn nghề Súng.
public sealed class GunSkillTestArena : MonoBehaviour
{
    // ======================== Cấu hình Inspector ========================

    [Header("Prefab & Vật liệu")]
    [Tooltip("Prefab nhân vật người chơi được spawn vào sân thử hoặc chế độ tích hợp.")]
    [SerializeField] private GameObject playerPrefab;
    [Tooltip("Prefab kẻ địch dùng để tạo bia tập luyện và boss trong sân thử.")]
    [SerializeField] private GameObject enemyPrefab;
    [Tooltip("Material mặc định dùng cho sprite súng, đạn, quái và hiệu ứng.")]
    [SerializeField] private Material spriteMaterial;

    [Header("Sprite & Spritesheet Súng - Đạn")]
    [Tooltip("Sprite thân súng cầm tay chính của người chơi.")]
    [SerializeField] private Sprite gunSprite;
    [Tooltip("Sprite súng cộng hưởng bay hai bên sườn (nhánh SMG Lõi 1).")]
    [SerializeField] private Sprite echoGunSprite;
    [Tooltip("Sprite đạn cơ bản và đạn boss sân thử.")]
    [SerializeField] private Sprite bulletSprite;
    [Tooltip("Spritesheet tia lửa đầu nòng và đạn súng lục cơ bản.")]
    [SerializeField] private Texture2D pistolShots;
    [Tooltip("Spritesheet tia lửa đầu nòng của nhánh Shotgun.")]
    [SerializeField] private Texture2D shotgunMuzzle;
    [Tooltip("Spritesheet tia lửa đầu nòng của nhánh SMG.")]
    [SerializeField] private Texture2D smgMuzzle;
    [Tooltip("Spritesheet đạn Plasma (SMG Lõi 2 - Hoả lực leo thang).")]
    [SerializeField] private Texture2D plasmaShot;
    [Tooltip("Spritesheet tia laser của súng cộng hưởng SMG.")]
    [SerializeField] private Texture2D echoLaser;
    [Tooltip("Spritesheet đạn băng của nâng cấp nhánh SMG.")]
    [SerializeField] private Texture2D iceLance;
    [Tooltip("Spritesheet tia lửa đầu nòng khi bắn đạn băng SMG.")]
    [SerializeField] private Texture2D frostBreath;
    [Tooltip("Spritesheet vệt đạn mặc định cho các nhánh súng.")]
    [SerializeField] private Texture2D gunTracer;
    [Tooltip("Spritesheet khói/lửa đầu nòng của nhánh Rocket.")]
    [SerializeField] private Texture2D cannonballMuzzle;
    [Tooltip("Sprite đạn xuyên thấu.")]
    [SerializeField] private Sprite piercingSprite;

    [Header("Atlas Kỹ năng Lõi & Chiêu cuối")]
    [Tooltip("Danh sách spritesheet theo thứ tự enum GunCoreTwo.Art.")]
    [SerializeField] private Texture2D[] coreTwoSheets;
    [Tooltip("Danh sách spritesheet cho hiệu ứng chiêu cuối (GunHexcoreUltimate.Art).")]
    [SerializeField] private Texture2D[] ultimateSheets;
    [Tooltip("Spritesheet hoạt ảnh lựu đạn ném của nhánh SMG.")]
    [SerializeField] private Texture2D grenadeAtlas;
    [Tooltip("Spritesheet hoạt ảnh thiên thạch rơi của chiêu cuối Mưa thiên thạch.")]
    [SerializeField] private Texture2D meteorAtlas;
    [Tooltip("Danh sách spritesheet hiệu ứng kỹ năng chuẩn (phần đầu của GunNewSkillArt.Clip).")]
    [SerializeField] private Texture2D[] updatedSkillSheets;
    [Tooltip("Danh sách spritesheet hiệu ứng pixel art (nối tiếp ngay sau updatedSkillSheets trong GunNewSkillArt.Clip).")]
    [SerializeField] private Texture2D[] pixelSkillSheets;
    [Tooltip("Material tách/lọc phát sáng dùng cho lửa, độc, vòng hồi máu và lốc xoáy.")]
    [SerializeField] private Material skillNoGlowMaterial;

    // ======================== Dữ liệu Tên & Trạng thái Runtime ========================

    private const float TargetRespawnDelay = 0.75f;
    private const float PlayerRetryDelay = 1.5f;
    private static readonly Vector2 PlayerStart = new Vector2(-5f, 0f);
    private static readonly Vector2[] TargetPositions =
    {
        new Vector2(0f, 0f), new Vector2(2f, 0f), new Vector2(4f, 0f), new Vector2(6f, 0f),
        new Vector2(0.65f, 1.1f), new Vector2(0.8f, -1.35f),
        new Vector2(3.6f, 2.3f), new Vector2(3.6f, -2.3f)
    };

    private static readonly string[] SkillNames = { "", "Đạn nảy", "Xuyên thấu", "Đạn bung toả" };
    private static readonly string[] BranchNames = { "Cơ bản", "Shotgun", "SMG", "Rocket" };
    internal const int BranchUpgradeCount = 3;
    internal const int MaxBranchUpgradeRank = GameplayProgressionRules.MaxBranchUpgradeRank;
    private static readonly string[,] UpgradeNames =
    {
        { "", "", "" },
        { "Thêm viên", "Đạn hẹp", "Đẩy lùi" },
        { "Đạn băng", "Ném lựu đạn", "Thêm đạn" },
        { "Bùng nổ", "Đẩy lùi", "Thêm đạn" }
    };
    private EnemyHealth[] targets = new EnemyHealth[20];
    private Camera labCamera;
    private WeaponAim weaponAim;
    private Vector2 panelScroll;
    private GUIStyle buttonStyle;
    private bool restartRequested;
    private Rigidbody2D player;
    private Transform targetRoot;
    private Transform effectsRoot;
    private GunSkillWeapon weapon;
    private readonly int[] passiveRanks = new int[PassiveCount];
    private GunBranch branch;
    private readonly Vector3Int[] ranksByBranch = new Vector3Int[4];
    private static readonly string[,] Level11Names =
    {
        { "", "", "", "" },
        { "Tắt", "Lưỡi đạn càn quét", "Áp lực công phá", "Phun lửa" },
        { "Tắt", "Kíp nổ liên hoàn", "Băng đạn cộng hưởng", "Hồi máu" },
        { "Tắt", "Vết rách không gian", "Xuyên kích hồi quy", "Thiên thương" }
    };
    private readonly int[] level11ByBranch = new int[4];
    private GunLevel11 level11;
    private static readonly string[,] CoreTwoNames =
    {
        { "", "" },
        { "Giáp phản pháo", "Lưỡi cưa bám đuổi" },
        { "Hoả lực leo thang", "Đạn phân rã" },
        { "Cổng xuyên kích", "Mỏ neo xuyên tâm" }
    };
    private readonly int[] coreTwoByBranch = new int[4];
    private GunCoreTwo coreTwo;
    private static readonly string[] UltimateNames =
    {
        "", "Lốc lửa", "Mưa thiên thạch", "Pháo đài cơ động",
        "Lồng đạn Hexcore"
    };
    private GunHexcoreUltimate ultimate;
    private HexcoreUltimate selectedUltimate;
    private Vector2 lastAimPoint;
    private bool bossMode;
    private bool hardBoss;
    private int practiceHealth;
    private float? playerRetryAt;
    private PlayerHealth playerHealth;
    private bool liveEnemyTargets;

    internal bool PlayerStanding => playerHealth != null ? playerHealth.CurrentHealth > 0 : practiceHealth > 0;
    internal string IntegratedUltimateStatus(int choice) => ultimate.SkillStatus((HexcoreUltimate)(choice + 1));
    internal int IntegratedHealth => playerHealth != null ? playerHealth.CurrentHealth : practiceHealth;
    internal int IntegratedMaximumHealth => playerHealth != null ? playerHealth.MaxHealth : 100;
    internal EnemyHealth[] IntegratedTargets => targets;
    internal Bounds IntegratedPlayerBounds
    {
        get
        {
            Collider2D playerCollider = player != null ? player.GetComponent<Collider2D>() : null;
            return playerCollider != null
                ? playerCollider.bounds
                : new Bounds(player != null ? (Vector3)player.position : Vector3.zero, Vector3.one * 0.5f);
        }
    }
    internal PlayerHealth IntegratedPlayerHealth => playerHealth;
    internal Transform IntegratedPlayerTransform => player != null ? player.transform : null;
    internal Camera IntegratedCamera => labCamera;

    // ======================== Giao tiếp Chế độ Tích hợp (Integrated API) ========================

    // Gắn danh sách quái thực tế từ Wave/Spawner trong BalancingTest thay cho bia tập luyện.
    internal void BindLiveEnemyTargets(EnemyHealth[] spawnedEnemies)
    {
        if (!liveEnemyTargets && targetRoot != null) ClearChildren(targetRoot);
        liveEnemyTargets = true;
        targets = spawnedEnemies;
        level11.SetTargets(targets);
        ultimate.SetTargets(targets);
        respawnAt = null;
    }

    // Áp dụng các chỉ số tốc độ di chuyển và tốc độ đánh từ CharacterProgressionTest.
    internal void SetIntegratedCoreStats(CharacterProgressionTest stats)
    {
        if (!Integrated) return;
        player.GetComponent<PlayerController>().LevelUpSpeedMultiplier = stats.MoveSpeedMultiplier;
        weapon.SetIntegratedCoreStats(stats);
    }

    internal void AddIntegratedBonusHealth(int amount)
    {
        if (!Integrated || !PlayerStanding || amount <= 0) return;
        if (playerHealth != null) playerHealth.IncreaseMaximumHealthAndHeal(amount);
        else practiceHealth += amount;
    }

    internal void RestorePracticeHealth(int amount)
    {
        if (!PlayerStanding || amount <= 0) return;
        if (playerHealth != null) playerHealth.Heal(amount);
        else practiceHealth = Mathf.Min(100, practiceHealth + amount);
    }

    // Trả về 0 sát thương nếu Giáp phản pháo (Shotgun Lõi 2) chặn thành công đòn đánh trong trận thật.
    internal int ModifyLiveCombatDamage(Vector2 source, int damage) => coreTwo.Block(source) ? 0 : damage;

    // Nhận sát thương từ Boss sân thử (có kiểm tra Giáp phản pháo và đặt lại sân nếu người chơi gục).
    internal void ReceiveBossAttack(Vector2 source, int damage)
    {
        if (!hardBoss || !PlayerStanding) return;
        if (coreTwo.Block(source)) return;
        if (playerHealth != null) playerHealth.TakeDamage(damage);
        else
        {
            practiceHealth = Mathf.Max(0, practiceHealth - Mathf.Max(0, damage));
            if (damage > 0) GameplayAudio.Play(this, 4);
        }
        weapon.ShowImpact(player.position, new Color(1f, 0.32f, 0.22f));
        if (!PlayerStanding)
        {
            weapon.ResetShots();
            ultimate.ResetEffects();
            if (!Integrated) playerRetryAt = Time.time + PlayerRetryDelay;
        }
    }
    [Header("Chế độ Tích hợp")]
    [Tooltip("Bật khi sân thử chạy nhúng trong BalancingTest (ẩn bảng IMGUI và nhường quyền điều khiển cho hệ thống tiến trình).")]
    [SerializeField] private bool integrated;
    internal bool Integrated { get => integrated; set => integrated = value; }

    internal void SetIntegratedBranch(int value) => branch = (GunBranch)(value + 1);
    internal const int RicochetChoice = (int)GunSkill.Ricochet - 1;
    internal const int PiercingChoice = (int)GunSkill.Piercing - 1;
    internal const int DeathScatterChoice = (int)GunSkill.DeathScatter - 1;
    internal const int PassiveCount = DeathScatterChoice + 1;

    internal void SetIntegratedPassive(int value, int rank) => passiveRanks[value] = rank;

    private void OnEnable() => EnemyHealth.Defeated += OnEnemyDefeated;
    private void OnDisable() => EnemyHealth.Defeated -= OnEnemyDefeated;

    // Kích hoạt kỹ năng bị động Đạn bung toả khi có kẻ địch bị hạ trong cùng scene.
    private void OnEnemyDefeated(EnemyHealth enemy)
    {
        int deathScatterRank = passiveRanks[DeathScatterChoice];
        if (deathScatterRank <= 0 || weapon == null || enemy.gameObject.scene != gameObject.scene) return;
        int count = GameplayProgressionRules.GunScatterBaseFragments + deathScatterRank - 1;
        weapon.ScatterFrom(enemy.transform.position, count);
    }
    internal static string BranchUpgradeName(int branchChoice, int index) => UpgradeNames[branchChoice + 1, index];
    internal int BranchUpgradeRank(int index) => ranksByBranch[(int)branch][index];

    internal void UpgradeIntegratedBranch(int index)
    {
        int branchIndex = (int)branch;
        if (branch == GunBranch.Basic) return;
        Vector3Int ranks = ranksByBranch[branchIndex];
        ranks[index] = Mathf.Min(MaxBranchUpgradeRank, ranks[index] + 1);
        ranksByBranch[branchIndex] = ranks;
    }

    internal static string BranchChoice(int i) => BranchNames[i + 1];
    internal static string PassiveChoice(int i) => SkillNames[i + 1];
    internal static string FirstCoreChoice(int b, int i) => Level11Names[b + 1, i + 1];
    internal static string SecondCoreChoice(int b, int i) => CoreTwoNames[b + 1, i];
    internal static string UltimateChoice(int i) => UltimateNames[i + 1];

    internal bool IntegratedCastMissingTarget { get; private set; }

    // Kích hoạt kỹ năng chủ động Q (slot 0), E (slot 1) hoặc R (slot 2) theo hướng con trỏ trong chế độ tích hợp.
    internal bool UseIntegratedSkill(int slot, int choice)
    {
        IntegratedCastMissingTarget = false;
        if (!PlayerStanding || branch == GunBranch.Basic) return false;
        UpdateMouseAim();
        if (slot == 2) return ultimate.Cast((HexcoreUltimate)(choice + 1), lastAimPoint);
        EnemyHealth target = null;
        float best = 5f * 5f;
        foreach (EnemyHealth enemy in targets)
        {
            if (enemy == null || enemy.CurrentHealth <= 0) continue;
            float distance = ((Vector2)enemy.transform.position - lastAimPoint).sqrMagnitude;
            if (distance > best) continue;
            target = enemy;
            best = distance;
        }
        bool needsTarget = slot == 0
            ? (branch == GunBranch.Spread ? choice == 1
                : branch == GunBranch.Burst ? choice == 0 : choice != 0)
            : branch == GunBranch.Piercing || choice == 1;
        if (target == null && needsTarget)
        {
            IntegratedCastMissingTarget = true;
            return false;
        }

        return slot == 0
            ? level11.TryIntegratedCast(branch, choice, target, weapon.MuzzlePosition, weaponAim.transform.right)
            : coreTwo.TryIntegratedCast(branch, choice, target, weaponAim.transform.right);
    }

    private bool movingTargets;
    private bool autoFire = true;
    private bool sturdyTargets;
    private float? respawnAt;

    // ======================== Unity Lifecycle & Điều phối Chính ========================

    // Tạo camera, người chơi, khẩu súng cùng các thành phần Lõi 1, Lõi 2, Chiêu cuối và spawn bia ban đầu.
    private void Awake()
    {
        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        labCamera = cameraObject.AddComponent<Camera>();
        labCamera.orthographic = true;
        labCamera.clearFlags = CameraClearFlags.SolidColor;
        labCamera.backgroundColor = new Color(0.09f, 0.11f, 0.16f);
        var playerObject = Instantiate(playerPrefab, PlayerStart, Quaternion.identity);
        playerObject.name = "Player";
        if (Integrated)
        {
            cameraObject.transform.SetParent(transform, true);
            playerObject.transform.SetParent(transform, true);
        }
        player = playerObject.GetComponent<Rigidbody2D>();
        playerHealth = playerObject.GetComponent<PlayerHealth>();
        FrameCamera();

        var gun = new GameObject("Gun");
        gun.transform.SetParent(player.transform, false);
        gun.transform.localPosition = new Vector3(0f, -0.12f, 0f);
        var visual = new GameObject("Gun art");
        visual.transform.SetParent(gun.transform, false);
        var renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sprite = gunSprite;
        renderer.sharedMaterial = spriteMaterial;
        renderer.sortingOrder = 3;
        visual.transform.localPosition = new Vector3(0.24f, 0f, 0f);
        float scale = 0.55f / renderer.sprite.bounds.size.x;
        visual.transform.localScale = new Vector3(scale, scale, 1f);
        var muzzle = new GameObject("FirePoint").transform;
        muzzle.SetParent(gun.transform, false);
        muzzle.localPosition = new Vector3(0.56f, 0f, 0f);
        weaponAim = gun.AddComponent<WeaponAim>();
        weaponAim.AimFromArena = true;

        targetRoot = new GameObject("Practice targets").transform;
        effectsRoot = new GameObject("Shots and effects").transform;
        if (Integrated)
        {
            targetRoot.SetParent(transform, true);
            effectsRoot.SetParent(transform, true);
        }
        weapon = gun.AddComponent<GunSkillWeapon>();
        weapon.Setup(muzzle, effectsRoot, spriteMaterial, bulletSprite, piercingSprite);
        weapon.SetPistolShots(pistolShots);
        weapon.SetBranchArt(shotgunMuzzle, smgMuzzle, gunTracer);
        weapon.SetEchoArt(echoLaser);
        weapon.SetPlasmaArt(plasmaShot);
        var importedArt = gameObject.AddComponent<GunNewSkillArt>();
        importedArt.Setup(updatedSkillSheets, pixelSkillSheets, skillNoGlowMaterial);
        weapon.SetRocketArt(cannonballMuzzle, importedArt);
        level11 = gameObject.AddComponent<GunLevel11>();
        level11.Setup(weapon, player.transform, effectsRoot, targets, importedArt, echoGunSprite);
        weapon.SetLevel11(level11);
        coreTwo = gameObject.AddComponent<GunCoreTwo>();
        coreTwo.Setup(weapon, player.transform, muzzle, spriteMaterial, coreTwoSheets, importedArt);
        weapon.SetCoreTwo(coreTwo);
        ultimate = gameObject.AddComponent<GunHexcoreUltimate>();
        ultimate.Setup(weapon, muzzle, spriteMaterial, targets, ultimateSheets, grenadeAtlas, meteorAtlas, importedArt);
        weapon.SetSmgUpgradeArt(iceLance, frostBreath, ultimate);
        ResetTargets();
    }

    // Cập nhật camera, hướng ngắm chuột, tái sinh bia và điều khiển nhịp bắn tự động mỗi frame.
    // NOTE: Chạy ở LateUpdate để sau khi nhân vật di chuyển xong trong Update mới canh lại camera và xoay súng cho khớp chuột.
    private void LateUpdate()
    {
        if (Integrated && Time.timeScale == 0f) return;
        if (restartRequested || (playerRetryAt.HasValue && Time.time >= playerRetryAt.Value))
        {
            restartRequested = false;
            RestartPractice();
        }

        FrameCamera();
        UpdateMouseAim();

        if (playerRetryAt.HasValue) return;
        RespawnWhenCleared();
        weapon.Select(passiveRanks[RicochetChoice], passiveRanks[PiercingChoice], branch, ranksByBranch[(int)branch]);
        if (!Integrated)
        {
            level11.Select(branch, level11ByBranch[(int)branch], ranksByBranch[(int)branch], bossMode);
            coreTwo.Select(branch, coreTwoByBranch[(int)branch], ranksByBranch[(int)branch], bossMode ? targets[0] : null);
            if (PlayerStanding && Keyboard.current?.rKey.wasPressedThisFrame == true)
                ultimate.Cast(selectedUltimate, lastAimPoint);
        }
        weapon.Tick(autoFire && (!hardBoss || PlayerStanding), lastAimPoint);
    }

    // ======================== Điều khiển Sân thử, Camera & Sinh Quái ========================

    // Tự động sinh lại đợt bia mới sau TargetRespawnDelay giây khi toàn bộ bia tập luyện bị hạ.
    private void RespawnWhenCleared()
    {
        if (liveEnemyTargets) return;
        foreach (EnemyHealth target in targets)
        {
            if (target != null && target.CurrentHealth > 0) return;
        }

        respawnAt ??= Time.time + TargetRespawnDelay;
        if (Time.time < respawnAt.Value) return;

        respawnAt = null;
        level11.ResetEffects(false);
        SpawnTargets();
    }

    private void SelectTargets(bool useBoss, bool useHardBoss)
    {
        if (bossMode == useBoss && hardBoss == useHardBoss) return;
        bossMode = useBoss;
        hardBoss = useHardBoss;
        restartRequested = true;
    }

    private void RestartPractice()
    {
        player.linearVelocity = Vector2.zero;
        player.position = PlayerStart;
        ResetTargets();
    }

    private static Rect ControlPanelRect()
    {
        float width = Mathf.Min(330f, Screen.width * 0.40f);
        return new Rect(Screen.width - width, 0f, width, Screen.height);
    }

    // Chuyển đổi toạ độ chuột từ pixel sang thế giới 2D theo mặt phẳng súng và xoay nòng theo con trỏ.
    private void UpdateMouseAim()
    {
        if (!weaponAim.isActiveAndEnabled || Mouse.current == null) return;
        Vector2 pointer = Mouse.current.position.ReadValue();
        if (!labCamera.pixelRect.Contains(pointer)) return;

        float depth = weaponAim.transform.position.z - labCamera.transform.position.z;
        Vector3 worldPoint = labCamera.ScreenToWorldPoint(new Vector3(pointer.x, pointer.y, depth));
        lastAimPoint = worldPoint;
        weaponAim.RotateTowards(worldPoint);
    }

    // Đặt lại camera theo nhân vật và giữ vùng hiển thị khớp với phần sân bên trái bảng điều khiển IMGUI.
    private void FrameCamera()
    {
        Vector3 center = player.transform.position;
        center.z = -10f;
        labCamera.transform.position = center;
        float playWidth = Integrated ? Screen.width : ControlPanelRect().x;
        labCamera.rect = Integrated ? new Rect(0f, 0f, 1f, 1f) : new Rect(0f, 0f, playWidth / Mathf.Max(1f, Screen.width), 1f);
        float playAspect = playWidth / Mathf.Max(1f, Screen.height);
        labCamera.orthographicSize = Mathf.Max(5f, 6.5f / Mathf.Max(0.1f, playAspect));
        if (labCamera.TryGetComponent(out BalancingMapBoundary boundary)) boundary.KeepCameraInside();
    }

    private void ResetTargets()
    {
        ClearChildren(targetRoot);
        ClearChildren(effectsRoot);
        level11.ResetEffects();
        coreTwo.ResetEffects();
        ultimate.ResetEffects();
        lastAimPoint = (Vector2)player.position + Vector2.right * 5f;
        if (playerHealth != null) playerHealth.RestoreFullHealth();
        else practiceHealth = 100;
        playerRetryAt = null;
        weapon.ResetShots();
        respawnAt = null;
        SpawnTargets();
    }

    internal void ConfigureIntegratedTargets(PracticeTargetMode mode, bool moving, bool sturdy)
    {
        liveEnemyTargets = false;
        bossMode = mode != PracticeTargetMode.Dummies;
        hardBoss = mode == PracticeTargetMode.AttackingBoss;
        movingTargets = moving;
        sturdyTargets = sturdy;
        ResetTargets();
    }

    private void SpawnTargets()
    {
        var mode = hardBoss ? PracticeTargetMode.AttackingBoss : bossMode ? PracticeTargetMode.BossDummy : PracticeTargetMode.Dummies;
        SpawnPracticeEnemies(targets, targetRoot, player.transform, Vector2.zero, mode,
            movingTargets, sturdyTargets, false, () => PlayerStanding, ReceiveBossAttack);
    }

    // Dựng lại toàn bộ bia hoặc Boss tập luyện theo chế độ được chọn (dùng chung cho cả sân thử Pháp sư qua tham số useMageMovement).
    internal void SpawnPracticeEnemies(EnemyHealth[] population, Transform root, Transform target, Vector2 offset,
        PracticeTargetMode mode, bool moving, bool sturdy, bool useMageMovement,
        System.Func<bool> targetAlive, System.Action<Vector2, int> receiveAttack)
    {
        System.Array.Clear(population, 0, population.Length);
        bool isBoss = mode != PracticeTargetMode.Dummies;
        bool attacks = mode == PracticeTargetMode.AttackingBoss;
        int count = isBoss ? 1 : Mathf.Min(population.Length, TargetPositions.Length);
        for (int i = 0; i < count; i++)
        {
            var enemy = Instantiate(enemyPrefab, TargetPositions[i] + offset, Quaternion.identity, root);
            enemy.name = attacks ? "Core two boss" : isBoss ? "Boss dummy" : "Target " + (i + 1);
            if (isBoss) enemy.transform.localScale *= 1.45f;
            var movement = enemy.GetComponent<EnemyController>();
            movement.SetTarget(target);
            movement.enabled = !attacks && (moving || useMageMovement);
            if (mode == PracticeTargetMode.Dummies && !moving) movement.SetTrainingDummy(true);
            if (attacks) movement.SetMoveSpeed(2.7f);
            enemy.AddComponent<GunSkillTargetEffects>().IgnorePush = isBoss;
            if (isBoss && useMageMovement) enemy.AddComponent<MageBossMarker>();
            if (enemy.TryGetComponent<EnemyMeleeAttack>(out var melee))
            {
                Destroy(melee);
                // NOTE: EnemyMeleeAttack đặt sẵn khoảng dừng 1.2 đơn vị trong Awake; bia tập không có đòn cận chiến nên reset về 0 để áp sát.
                // EnemyMeleeAttack sets a 1.2-unit stopping distance in Awake.
                // Practice enemies have no melee attack, so let movers reach contact range.
                if (!attacks && (moving || useMageMovement)) movement.SetStopDistance(0f);
            }
            foreach (var renderer in enemy.GetComponentsInChildren<SpriteRenderer>())
                renderer.sharedMaterial = spriteMaterial;
            population[i] = enemy.GetComponent<EnemyHealth>();
            population[i].InitializeHealth(attacks ? 2500 : isBoss ? 1500 : sturdy ? 100 : i == 0 ? 50 : 100);
            if (attacks)
                enemy.AddComponent<GunLabBoss>().Setup(target, bulletSprite, spriteMaterial, targetAlive, receiveAttack, offset);
        }
    }

    private static void ClearChildren(Transform root)
    {
        foreach (Transform child in root)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

    // ======================== Giao diện IMGUI Sân thử ========================

    // Vẽ thanh HP trên đầu bia, tâm ngắm chiêu cuối và bảng nút điều khiển bên phải màn hình khi chạy độc lập.
    private void OnGUI()
    {
        if (Integrated) return;
        DrawTargetHealth();
        DrawUltimateAim();

        Rect panel = ControlPanelRect();
        Color original = GUI.color;
        GUI.color = new Color(0.095f, 0.12f, 0.18f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        GUI.color = original;
        buttonStyle ??= new GUIStyle(GUI.skin.button) { wordWrap = true, alignment = TextAnchor.MiddleLeft };
        GUILayout.BeginArea(new Rect(panel.x + 8f, 8f, panel.width - 16f, panel.height - 16f));
        GUILayout.Label("Sân thử súng", GUI.skin.box);
        if (hardBoss)
        {
            string status = playerRetryAt.HasValue
                ? $"Thử lại sau {Mathf.Max(0f, playerRetryAt.Value - Time.time):0.0}s"
                : $"Người chơi · {IntegratedHealth}/100 HP";
            GUILayout.Label(status);
        }

        panelScroll = GUILayout.BeginScrollView(panelScroll, false, true);
        DrawUltimateControls();
        DrawWeaponControls();
        DrawPracticeControls();
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    private void DrawTargetHealth()
    {
        foreach (EnemyHealth target in targets)
        {
            if (target == null || target.CurrentHealth <= 0) continue;
            Vector3 screen = labCamera.WorldToScreenPoint(target.transform.position + Vector3.up * 0.55f);
            if (!labCamera.pixelRect.Contains(new Vector2(screen.x, screen.y))) continue;
            GUI.Label(new Rect(screen.x - 25f, Screen.height - screen.y, 100f, 22f), $"{target.CurrentHealth} HP");
        }
    }

    private void DrawUltimateAim()
    {
        if (selectedUltimate == HexcoreUltimate.None || selectedUltimate == HexcoreUltimate.Turret) return;
        Vector2 aim = ultimate.GroundAim(lastAimPoint);
        Vector3 point = labCamera.WorldToScreenPoint(aim);
        if (!labCamera.pixelRect.Contains(new Vector2(point.x, point.y))) return;

        float x = point.x;
        float y = Screen.height - point.y;
        Color old = GUI.color;
        GUI.color = new Color(0.43f, 0.92f, 1f, 0.7f);
        GUI.DrawTexture(new Rect(x - 9f, y, 6f, 1f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(x + 4f, y, 6f, 1f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(x, y - 9f, 1f, 6f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(x, y + 4f, 1f, 6f), Texture2D.whiteTexture);
        GUI.color = old;
    }

    private void DrawUltimateControls()
    {
        GUILayout.Label("Lõi Hexcore · chọn một", GUI.skin.box);
        for (int i = 1; i < UltimateNames.Length; i++)
        {
            var choice = (HexcoreUltimate)i;
            if (StateButton(UltimateNames[i], selectedUltimate == choice, true))
                selectedUltimate = selectedUltimate == choice ? HexcoreUltimate.None : choice;
        }

        string status;
        if (selectedUltimate == HexcoreUltimate.None)
            status = "Chọn chiêu cuối để dùng phím R";
        else if (!PlayerStanding)
            status = "Chờ sân đặt lại";
        else if (selectedUltimate == HexcoreUltimate.Turret && ultimate.TurretCount >= GunHexcoreUltimate.TurretLimit)
            status = $"Đủ {GunHexcoreUltimate.TurretLimit} trụ";
        else if (selectedUltimate == HexcoreUltimate.Tornado && ultimate.TornadoCharges == 0)
            status = "Hết lượt Lốc lửa";
        else if (ultimate.CooldownLeft > 0f)
            status = $"Hồi chiêu · {ultimate.CooldownLeft:0.0}s";
        else
            status = "R · Tung chiêu";

        if (selectedUltimate == HexcoreUltimate.Turret)
            status += $" ({ultimate.TurretCount}/{GunHexcoreUltimate.TurretLimit} trụ)";
        if (selectedUltimate == HexcoreUltimate.Tornado)
        {
            status += $" · Lốc {ultimate.TornadoCharges}/{GunHexcoreUltimate.TornadoCapacity}";
            if (ultimate.TornadoRechargeLeft > 0f)
                status += $" · Hồi 1 lượt sau {ultimate.TornadoRechargeLeft:0.0}s";
        }
        GUILayout.Label(status, GUI.skin.box);
    }

    private void DrawWeaponControls()
    {
        // NOTE: Giữ cố định nhánh hiển thị trong suốt sự kiện IMGUI hiện tại để tránh lệch layout giữa pha Layout và Repaint khi vừa bấm đổi nhánh.
        // Keep the same control layout for the whole IMGUI event when a button changes the branch.
        GunBranch shownBranch = branch;
        GUILayout.Label("Nhánh súng", GUI.skin.box);
        for (int i = 0; i < BranchNames.Length; i++)
            if (StateButton(BranchNames[i], shownBranch == (GunBranch)i, true))
                branch = (GunBranch)i;

        GUILayout.Label("Kỹ năng cơ bản", GUI.skin.box);
        for (int i = 0; i < PassiveCount; i++)
        {
            bool enabled = passiveRanks[i] > 0;
            if (StateButton(PassiveChoice(i), enabled))
                passiveRanks[i] = enabled ? 0 : 1;
        }

        if (shownBranch == GunBranch.Basic) return;

        int index = (int)shownBranch;
        GUILayout.Label("Nâng cấp nhánh", GUI.skin.box);
        var ranks = ranksByBranch[index];
        for (int i = 0; i < BranchUpgradeCount; i++)
            if (PanelButton($"{UpgradeNames[index, i]} · {ranks[i]}/{MaxBranchUpgradeRank}", ranks[i] > 0))
                ranks[i] = (ranks[i] + 1) % (MaxBranchUpgradeRank + 1);
        ranksByBranch[index] = ranks;

        GUILayout.Label("Lõi đầu · chọn một", GUI.skin.box);
        for (int i = 1; i <= 3; i++)
            if (StateButton(Level11Names[index, i], level11ByBranch[index] == i))
                level11ByBranch[index] = level11ByBranch[index] == i ? 0 : i;

        GUILayout.Label("Lõi hai · bật độc lập", GUI.skin.box);
        for (int i = 0; i < 2; i++)
        {
            int bit = 1 << i;
            if (StateButton(CoreTwoNames[index, i], (coreTwoByBranch[index] & bit) != 0))
                coreTwoByBranch[index] ^= bit;
        }
    }

    private void DrawPracticeControls()
    {
        GUILayout.Label("Mục tiêu và sân thử", GUI.skin.box);
        if (StateButton("Bia thường", !bossMode, true)) SelectTargets(false, false);
        if (StateButton("Bia boss · 1.500 HP", bossMode && !hardBoss, true)) SelectTargets(true, false);
        if (StateButton("Boss tấn công · 2.500 HP", hardBoss, true)) SelectTargets(true, true);

        if (StateButton("Tự bắn", autoFire))
        {
            autoFire = !autoFire;
            if (!autoFire) weapon.ResetShots();
        }

        bool previousEnabled = GUI.enabled;
        GUI.enabled = previousEnabled && !hardBoss;
        if (StateButton("Bia di chuyển", movingTargets && !hardBoss))
        {
            movingTargets = !movingTargets;
            foreach (EnemyHealth target in targets)
                if (target != null) target.GetComponent<EnemyController>().enabled = movingTargets;
        }

        GUI.enabled = previousEnabled && !bossMode;
        if (StateButton("Bia 100 HP · lượt sau", sturdyTargets && !bossMode))
            sturdyTargets = !sturdyTargets;
        GUI.enabled = previousEnabled;
        if (PanelButton("Đặt lại sân", false)) restartRequested = true;
    }

    private bool StateButton(string name, bool active, bool exclusive = false)
    {
        string state = exclusive ? (active ? "Đã chọn" : "Chọn") : (active ? "Bật" : "Tắt");
        return PanelButton($"{state} · {name}", active);
    }

    private bool PanelButton(string label, bool active)
    {
        Color previous = GUI.backgroundColor;
        GUI.backgroundColor = active ? new Color(0.49f, 0.82f, 0.72f) : Color.white;
        bool clicked = GUILayout.Button(label, buttonStyle, GUILayout.MinHeight(29f));
        GUI.backgroundColor = previous;
        return clicked;
    }
}
