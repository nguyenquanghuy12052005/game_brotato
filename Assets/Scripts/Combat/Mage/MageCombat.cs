using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Bộ điều phối chiến đấu chính của Pháp sư: xử lý đòn đánh tự động theo 4 nguyên tố (Fire, Ice, Light, Dark) và kỹ năng khởi đầu.
// Gắn lên object Player, hỗ trợ cả chế độ preview độc lập lẫn chế độ tích hợp trong BalancingTest.
[RequireComponent(typeof(MageLoadout), typeof(MageAim), typeof(MageEffectLibrary))]
public sealed class MageCombat : MonoBehaviour
{
    // ======================== Cấu hình Inspector ========================
    [Header("Chu kỳ ra đòn theo nguyên tố")]
    [Tooltip("Thời gian giãn cách cơ bản giữa các đòn nguyên tố Hỏa (giây).")]
    [SerializeField] private float fireInterval = 0.8f;
    [Tooltip("Thời gian giãn cách cơ bản giữa các đòn nguyên tố Băng (giây).")]
    [SerializeField] private float iceInterval = 1f;
    [Tooltip("Thời gian giãn cách cơ bản giữa các lần gọi cột sáng nguyên tố Quang (giây).")]
    [SerializeField] private float lightInterval = 2.5f;
    [Tooltip("Thời gian giãn cách cơ bản giữa các phát bắn nguyên tố Ám (giây).")]
    [SerializeField] private float darkInterval = 1f;

    // ======================== Trạng thái Runtime & Tích hợp ========================
    private MageLoadout loadout;
    private MageAim aim;
    private MageEffectLibrary effects;
    private PlayerHealth health;
    private PlayerController movement;
    private MageUltimate ultimate;
    private MageExperience experience;
    private MageLevelProgression progression;
    private CharacterProgressionTest integratedCoreStats;
    private float nextAttack, nextStarter;
    private readonly float[] integratedStarterCooldowns = new float[3];
    internal bool Integrated { get; set; }

    // Gắn tham chiếu hệ thống chỉ số chung khi chạy ở chế độ tích hợp và đồng bộ tốc độ di chuyển.
    internal void SetIntegratedCoreStats(CharacterProgressionTest stats)
    {
        integratedCoreStats = Integrated ? stats : null;
        if (movement != null && integratedCoreStats != null)
            movement.LevelUpSpeedMultiplier = integratedCoreStats.MoveSpeedMultiplier;
    }

    // Kích hoạt kỹ năng khởi đầu theo chỉ số slot (0: Heal, 1: Shockwave, 2: Gravity) trong chế độ tích hợp.
    internal bool UseIntegratedStarter(int index)
    {
        if (health.CurrentHealth <= 0 || Time.time < integratedStarterCooldowns[index]) return false;
        // NOTE: Tạm hoán đổi nextStarter với cooldown riêng của từng ô kỹ năng để tái sử dụng UseStarter mà không làm lệch cooldown preview.
        float before = nextStarter;
        nextStarter = integratedStarterCooldowns[index];
        bool cast = UseStarter((MageStarterSkill)index);
        integratedStarterCooldowns[index] = nextStarter;
        nextStarter = before;
        return cast;
    }
    private int fireShots;
    private readonly HashSet<MageEnemyStatus> tracked = new HashSet<MageEnemyStatus>();
    private readonly Dictionary<MageEnemyStatus, int> lightHits = new Dictionary<MageEnemyStatus, int>();
    private readonly Dictionary<MageEnemyStatus, int> darkHits = new Dictionary<MageEnemyStatus, int>();

    internal float IntegratedStarterRemaining(int index) => Mathf.Max(0f, integratedStarterCooldowns[index] - Time.time);
    public float StarterRemaining => Mathf.Max(0f, nextStarter - Time.time);
    public MageEffectLibrary Effects => effects;
    public MageLoadout Loadout => loadout;
    public MageLevelProgression Progression => progression;

    public void ResetPreviewStarter() { nextStarter = 0f; }
    public void TryUseStarter()
    {
        if (health.CurrentHealth > 0 && progression.CanUseStarter && Time.time >= nextStarter)
            UseStarter(loadout.StarterSkill);
    }
    public void ResetPreviewElement() { nextAttack = 0f; fireShots = 0; }

    // ======================== Unity Lifecycle ========================
    private void Awake()
    {
        loadout = GetComponent<MageLoadout>();
        aim = GetComponent<MageAim>();
        effects = GetComponent<MageEffectLibrary>();
        health = GetComponent<PlayerHealth>();
        movement = GetComponent<PlayerController>();
        ultimate = GetComponent<MageUltimate>();
        if (Integrated && integratedCoreStats != null)
            movement.LevelUpSpeedMultiplier = integratedCoreStats.MoveSpeedMultiplier;
        // NOTE: Ở chế độ tích hợp (BalancingTest), hệ thống tiến trình chung quản lý EXP và nâng cấp nên bỏ qua việc tự thêm component tiến trình riêng.
        if (Integrated) return;
        experience = GetComponent<MageExperience>();
        if (experience == null) experience = gameObject.AddComponent<MageExperience>();
        progression = GetComponent<MageLevelProgression>();
        if (progression == null) progression = gameObject.AddComponent<MageLevelProgression>();
        progression.Initialize(this, loadout, experience, movement, health, ultimate);
    }

    private void Update()
    {
        if (health.CurrentHealth <= 0 || Time.timeScale == 0f || (!Integrated && progression.IsChoosing)) return;
        if (!Integrated && Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
            TryUseStarter();
        if (Time.time < nextAttack) return;
        switch (loadout.Element)
        {
            case MageElement.Fire: Fire(); nextAttack = Time.time + AdjustAttackInterval(fireInterval); break;
            case MageElement.Ice: Ice(); nextAttack = Time.time + AdjustAttackInterval(iceInterval); break;
            case MageElement.Light: StartCoroutine(Light()); nextAttack = Time.time + AdjustAttackInterval(lightInterval); break;
            case MageElement.Dark: Dark(); nextAttack = Time.time + AdjustAttackInterval(darkInterval); break;
        }
    }

    // ======================== Tiện ích & Truy vấn mục tiêu ========================
    // Quy đổi chu kỳ đánh theo tốc độ đánh từ nâng cấp Pháp sư và chỉ số chung.
    private float AdjustAttackInterval(float interval)
    {
        float progressionSpeed = progression != null ? progression.AttackSpeedMultiplier : 1f;
        float coreSpeed = Integrated && integratedCoreStats != null ? integratedCoreStats.AttackSpeedMultiplier : 1f;
        return interval / (progressionSpeed * coreSpeed);
    }

    // Lấy hoặc tự động gắn component MageEnemyStatus để theo dõi hiệu ứng bất lợi trên quái.
    public MageEnemyStatus Status(EnemyHealth enemy)
    {
        if (enemy == null || enemy.CurrentHealth <= 0) return null;
        MageEnemyStatus status = enemy.GetComponent<MageEnemyStatus>();
        if (status == null) status = enemy.gameObject.AddComponent<MageEnemyStatus>();
        status.SetEffects(effects);
        status.SetIntegratedCoreStats(Integrated ? integratedCoreStats : null);
        if (tracked.Add(status)) status.Died += OnEnemyDied;
        return status;
    }

    // Gây sát thương phép lên quái và cộng điểm tích tụ chiêu cuối (nếu countsForOrb = true).
    public void Damage(EnemyHealth enemy, int amount, bool countsForOrb = true)
    {
        MageEnemyStatus status = Status(enemy);
        if (status == null || amount <= 0) return;
        status.TakeMagicDamage(amount);
        if (countsForOrb && ultimate != null) ultimate.NotifyHit();
    }

    // Tìm toàn bộ quái còn sống trong bán kính quanh tâm (lọc trùng khi quái có nhiều collider).
    public List<EnemyHealth> Enemies(Vector2 center, float radius)
    {
        var found = new List<EnemyHealth>();
        var seen = new HashSet<EnemyHealth>();
        foreach (Collider2D collider in Physics2D.OverlapCircleAll(center, radius))
        {
            EnemyHealth enemy = collider.GetComponentInParent<EnemyHealth>();
            if (enemy != null && enemy.CurrentHealth > 0 && seen.Add(enemy)) found.Add(enemy);
        }
        return found;
    }

    // Tìm quái gần nhất trong bán kính, có thể ưu tiên quái chưa dính lời nguyền hoặc chỉ chọn quái đã bị nguyền.
    public EnemyHealth Nearest(Vector2 center, float radius, bool preferUncursed = false, bool requireCursed = false)
    {
        EnemyHealth best = null;
        float bestDistance = radius * radius;
        foreach (EnemyHealth enemy in Enemies(center, radius))
        {
            bool cursed = enemy.GetComponent<MageEnemyStatus>()?.IsCursed == true;
            if ((preferUncursed && cursed) || (requireCursed && !cursed)) continue;
            float distance = ((Vector2)enemy.transform.position - center).sqrMagnitude;
            if (distance < bestDistance) { best = enemy; bestDistance = distance; }
        }
        return best;
    }

    // Khởi tạo đạn phép thuật kèm hiệu ứng hình ảnh và callback xử lý khi trúng mục tiêu.
    public MageProjectile Projectile(MageEffectId effect, Vector2 origin, Vector2 direction,
        EnemyHealth target, float speed, float life, System.Action<EnemyHealth> onHit, float scale = 0.7f)
    {
        MageEffectPlayer visual = effects.Play(effect, origin, scale, null, 12, true);
        if (visual == null) return null;
        visual.transform.rotation = Quaternion.Euler(0f, 0f,
            Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        MageProjectile projectile = visual.gameObject.AddComponent<MageProjectile>();
        projectile.Initialize(direction, target, speed, life, onHit);
        return projectile;
    }

    // ======================== Kỹ năng khởi đầu (Starter) ========================
    // Thực thi kỹ năng khởi đầu tương ứng (Heal / Shockwave / Gravity) và cập nhật cooldown.
    private bool UseStarter(MageStarterSkill selection)
    {
        switch (selection)
        {
            case MageStarterSkill.Heal:
                if (!health.Heal(25) && !Integrated) return false;
                effects.Play(MageEffectId.Heal, transform.position, 0.8f, transform);
                GameplayAudio.Play(this, 78);
                nextStarter = Time.time + GameplayProgressionRules.MageHealCooldown;
                return true;
            case MageStarterSkill.Shockwave:
            {
                // Keep only the initial burst and expanding wave; later lingering
                // rings and sparks made the attack look like repeated explosions.
                MageEffectPlayer shockwave = effects.Play(
                    MageEffectId.Shockwave, transform.position, 1.25f, transform);
                if (shockwave != null)
                {
                    shockwave.SetFrameLimit(14);
                    shockwave.SetAnimationSpeed(0.45f);
                }
                foreach (EnemyHealth enemy in Enemies(transform.position, 2.5f))
                {
                    MageEnemyStatus status = Status(enemy);
                    Damage(enemy, 15);
                    if (status != null && !status.IsBoss && enemy != null && enemy.CurrentHealth > 0)
                    {
                        Vector2 away = ((Vector2)enemy.transform.position - (Vector2)transform.position).normalized;
                        enemy.transform.position += (Vector3)(away * 1f);
                    }
                }
                nextStarter = Time.time + GameplayProgressionRules.MageShockwaveCooldown;
                GameplayAudio.Play(this, 79);
                return true;
            }
            case MageStarterSkill.Gravity:
                StartCoroutine(Gravity(aim.PointAtMouse(7f)));
                nextStarter = Time.time + GameplayProgressionRules.MageGravityCooldown;
                return true;
            default: return false;
        }
    }

    // Tạo hố trọng lực tại vị trí chỉ định trong 4 giây: làm chậm, hút quái vào tâm và gây sát thương theo thời gian.
    private IEnumerator Gravity(Vector2 center)
    {
        GameplayAudio.Play(this, 80);
        MageEffectPlayer visual = effects.Play(MageEffectId.Gravity, center, 1.6f);
        float end = Time.time + 4f;
        var progress = new Dictionary<MageEnemyStatus, float>();
        while (Time.time < end)
        {
            foreach (EnemyHealth enemy in Enemies(center, 2.5f))
            {
                MageEnemyStatus status = Status(enemy);
                if (status == null) continue;
                status.SetGravitySlow(0.35f);
                status.SetGravityPull(center, 2.5f);
                // NOTE: Tích lũy sát thương theo thời gian (3 sát thương/giây) rồi làm tròn xuống thành số nguyên để không mất phần lẻ giữa các frame.
                progress.TryGetValue(status, out float value);
                value += 3f * Time.deltaTime;
                int damage = Mathf.FloorToInt(value);
                if (damage > 0) { Damage(enemy, damage); value -= damage; }
                progress[status] = value;
            }
            yield return null;
        }
        if (visual != null) Destroy(visual.gameObject);
    }

    // ======================== Kỹ năng theo nguyên tố ========================
    // Đòn đánh nguyên tố Hỏa: bắn cầu lửa theo hướng ngắm, phát 2 cầu phụ mỗi phát bắn thứ 3 nếu có nâng cấp ExtraFireballs.
    private void Fire()
    {
        fireShots++;
        LaunchFire(aim.Direction, 1f);
        if (loadout.ExtraFireballs && fireShots % 3 == 0)
        {
            GameplayAudio.Play(this, 84);
            LaunchFire(Quaternion.Euler(0f, 0f, 16f) * aim.Direction, 0.6f);
            LaunchFire(Quaternion.Euler(0f, 0f, -16f) * aim.Direction, 0.6f);
        }
    }

    private void LaunchFire(Vector2 direction, float factor)
    {
        GameplayAudio.Play(this, 81);
        Projectile(MageEffectId.Fireball, aim.CastPoint, direction, null, 9f, 2f,
            enemy => FireExplosion(enemy.transform.position, factor), 0.7f);
    }

    // Tạo vụ nổ Hỏa tại điểm va chạm, gây sát thương diện rộng và áp trạng thái thiêu đốt (Burn).
    private void FireExplosion(Vector2 center, float factor)
    {
        GameplayAudio.Play(this, 81, GameplayAudio.Phase.Hit);
        effects.Play(MageEffectId.Explosion, center, 0.65f);
        // NOTE: Hệ số ở chế độ tích hợp được giảm nhẹ so với scene preview để cân bằng với các nâng cấp chung.
        foreach (EnemyHealth enemy in Enemies(center, 1.5f * (1f + (Integrated ? 0.10f : 0.2f) * loadout.BlastRadius)))
        {
            MageEnemyStatus status = Status(enemy);
            float bonus = loadout.FocusBurning && status != null && status.IsBurning ? 1.3f : 1f;
            if (bonus > 1f) GameplayAudio.Play(this, 85, GameplayAudio.Phase.Hit);
            Damage(enemy, Mathf.RoundToInt(CombatBalanceTrialSettings.MageFireDamage *
                (1f + (Integrated ? 0.10f : 0.15f) * loadout.BlastPower) * factor * bonus));
            if (status != null && enemy != null && enemy.CurrentHealth > 0)
            {
                status.ApplyBurn(4f * (1f + (Integrated ? 0.12f : 0.25f) * loadout.BurnPower), loadout.LongBurn ? 5f : 3f);
                if (loadout.LongBurn) GameplayAudio.Play(this, 83, GameplayAudio.Phase.Travel);
            }
        }
    }

    // Đòn đánh nguyên tố Băng: thổi luồng băng hình nón (góc 35 độ quanh hướng ngắm), gây sát thương, làm chậm và đóng băng.
    private void Ice()
    {
        GameplayAudio.Play(this, 87);
        Vector2 origin = transform.position;
        MageEffectPlayer breath = effects.Play(MageEffectId.IceBreath,
            aim.CastPoint + aim.Direction * 1.8f, 0.9f);
        if (breath != null) breath.FollowAim(aim, 1.8f);
        foreach (EnemyHealth enemy in Enemies(origin, 3f))
        {
            Vector2 delta = (Vector2)enemy.transform.position - origin;
            if (Vector2.Angle(aim.Direction, delta) > 35f) continue;
            MageEnemyStatus status = Status(enemy);
            if (status == null) continue;
            bool brittle = status.IsFrozen && loadout.Brittle;
            int coldStacks = status.ColdFocusStacks;
            float bonus = 1f + (status.IsChilled ? (Integrated ? 0.10f : 0.15f) * loadout.ChilledDamage : 0f)
                + (brittle ? 0.35f : 0f)
                + (loadout.ColdFocus ? 0.1f * coldStacks : 0f);
            if (brittle) GameplayAudio.Play(this, 91, GameplayAudio.Phase.Hit);
            Damage(enemy, Mathf.RoundToInt(15f * bonus));
            GameplayAudio.Play(this, 87, GameplayAudio.Phase.Hit);
            if (enemy == null || enemy.CurrentHealth <= 0) continue;
            float slow = Integrated
                ? (loadout.DeepCold ? 0.45f : 0.30f) + 0.05f * loadout.StrongerSlow
                : loadout.DeepCold ? 0.45f : 0.3f + 0.1f * loadout.StrongerSlow;
            bool frozen = status.ApplyIceHit(slow, loadout.DeepCold ? 3.5f : 2.5f,
                2f + (Integrated ? 0.25f : 0.5f) * loadout.LongerFreeze, loadout.ColdFocus);
            if (loadout.DeepCold && !status.IsBoss) GameplayAudio.Play(this, 89, GameplayAudio.Phase.Hit, .65f);
            if (loadout.ColdFocus && status.ColdFocusStacks > coldStacks) GameplayAudio.Play(this, 90);
            if (frozen && loadout.SpreadCold)
            {
                GameplayAudio.Play(this, 92, GameplayAudio.Phase.Travel);
                int applied = 0;
                foreach (EnemyHealth nearby in Enemies(enemy.transform.position, 2.5f))
                {
                    if (nearby == enemy) continue;
                    Status(nearby)?.AddIceMark(slow, 2.5f);
                    if (++applied >= 2) break;
                }
            }
        }
    }

    // Đòn đánh nguyên tố Quang: triệu hồi cột ánh sáng tại vị trí chuột và phóng nhiều xung sát thương theo nhịp 0.25s.
    private IEnumerator Light()
    {
        GameplayAudio.Play(this, 93);
        Vector2 center = aim.PointAtMouse(7f);
        effects.Play(MageEffectId.LightPillar, center, 0.9f);
        float radius = 1.2f * (1f + (Integrated ? 0.10f : 0.2f) * loadout.PillarRadius);
        int pulses = 4 + loadout.ExtraPulses;
        for (int i = 0; i < pulses; i++)
        {
            LightPulse(center, radius, 1f, Integrated && i >= 4 ? 0.5f : 1f);
            yield return new WaitForSeconds(0.25f);
        }
        if (loadout.Afterglow) LightPulse(center, radius, 0.5f);
        if (movement != null) movement.ExternalSpeedMultiplier = 1f;
    }

    // Gây sát thương một nhịp xung của cột sáng, tăng tốc chạy (GuideLight), làm lóa (Dazzle) và kích hoạt Trừng phạt (Judgement) mỗi 3 lần trúng.
    private void LightPulse(Vector2 center, float radius, float factor, float upgradePulsePower = 1f)
    {
        if (loadout.GuideLight && movement != null)
        {
            bool inside = Vector2.Distance(transform.position, center) <= radius;
            if (inside && movement.ExternalSpeedMultiplier <= 1f) GameplayAudio.Play(this, 97, GameplayAudio.Phase.Travel);
            movement.ExternalSpeedMultiplier = inside ? 1.25f : 1f;
        }
        foreach (EnemyHealth enemy in Enemies(center, radius))
        {
            MageEnemyStatus status = Status(enemy);
            Damage(enemy, Mathf.RoundToInt(8f * (1f + (Integrated ? 0.10f : 0.15f) * loadout.PulsePower) * factor * upgradePulsePower));
            GameplayAudio.Play(this, factor < 1f ? 95 : 93, GameplayAudio.Phase.Hit, .72f);
            if (status == null) continue;
            if (loadout.Dazzle && !status.IsBoss)
            {
                status.SetDazzled();
                GameplayAudio.Play(this, 98, GameplayAudio.Phase.Hit, .65f);
            }
            if (!loadout.Judgement || enemy == null || enemy.CurrentHealth <= 0) continue;
            lightHits.TryGetValue(status, out int hits);
            if (++hits >= 3)
            {
                effects.Play(MageEffectId.Smite, enemy.transform.position, 0.75f);
                GameplayAudio.Play(this, 96, GameplayAudio.Phase.Hit);
                Damage(enemy, 18);
                hits = 0;
            }
            lightHits[status] = hits;
        }
    }

    // Đòn đánh nguyên tố Ám: bắn tia hắc ám đuổi mục tiêu gần nhất, áp lời nguyền (Curse) và kích nổ (Torment) ở đòn thứ 3.
    private void Dark()
    {
        int baseCap = loadout.ManySeals ? 5 : 3;
        int cap = Integrated ? baseCap + loadout.ExtraCurseTargets
            : Mathf.Max(baseCap, 3 + loadout.ExtraCurseTargets);
        int cursed = CountNearbyCurses();
        EnemyHealth target = Nearest(transform.position, 7f, cursed < cap, Integrated && cursed >= cap);
        if (target == null) target = Nearest(transform.position, 7f);
        if (target == null) return;
        GameplayAudio.Play(this, 99);
        Projectile(MageEffectId.DarkMissile, aim.CastPoint, aim.Direction, target, 8f, 2f, hit =>
        {
            MageEnemyStatus status = Status(hit);
            Damage(hit, 8);
            GameplayAudio.Play(this, 99, GameplayAudio.Phase.Hit);
            if (hit == null || hit.CurrentHealth <= 0 || status == null) return;
            if (loadout.ManySeals && cursed >= 3 && cursed < cap && !status.IsCursed)
                GameplayAudio.Play(this, 101, volume: .6f);
            if (!Integrated || status.IsCursed || CountNearbyCurses() < cap)
            {
                ApplyDarkCurse(status);
                if (loadout.Frailty) GameplayAudio.Play(this, 103, GameplayAudio.Phase.Hit, .65f);
            }
            darkHits.TryGetValue(status, out int hits);
            if (loadout.Torment && ++hits >= 3)
            {
                effects.Play(MageEffectId.Implosion, hit.transform.position, 0.75f);
                GameplayAudio.Play(this, 102, GameplayAudio.Phase.Hit);
                Damage(hit, 25);
                hits = 0;
            }
            darkHits[status] = hits;
        });
    }

    // Đếm số quái đang chịu lời nguyền trong bán kính 7 đơn vị quanh Pháp sư.
    private int CountNearbyCurses()
    {
        int count = 0;
        foreach (EnemyHealth enemy in Enemies(transform.position, 7f))
            if (enemy.GetComponent<MageEnemyStatus>()?.IsCursed == true) count++;
        return count;
    }

    // Tính toán chỉ số làm chậm và giảm sát thương của lời nguyền rồi áp lên trạng thái quái.
    private void ApplyDarkCurse(MageEnemyStatus status, bool transferred = false)
    {
        float weakness = (Integrated ? 0.035f : 0.06f) * loadout.CurseWeakness;
        bool frailty = loadout.Frailty && (Integrated || !transferred);
        float slow = Integrated ? (frailty ? 0.25f : 0.15f) + weakness
            : Mathf.Max(frailty ? 0.25f : 0f, 0.15f + weakness);
        float reduction = Integrated ? (frailty ? 0.2f : 0f) + weakness
            : Mathf.Max(frailty ? 0.2f : 0f, weakness);
        status.ApplyCurse(5f * (1f + (Integrated ? 0.12f : 0.25f) * loadout.CursePower), 4f, slow, reduction);
    }

    // ======================== Sự kiện & Dọn dẹp ========================
    // Xử lý khi quái chết: cộng EXP (trừ hình nộm), kích nổ xác cháy (DeathExplosion) hoặc truyền lời nguyền (Testament).
    private void OnEnemyDied(MageEnemyStatus dead)
    {
        EnemyController enemyController = dead.Health != null
            ? dead.Health.GetComponent<EnemyController>() : null;
        // NOTE: Bỏ qua hình nộm tập (TrainingDummy) khi cộng EXP để tránh farm cấp vô hạn trong phòng thử nghiệm.
        if (experience != null && dead.Health != null &&
            (enemyController == null || !enemyController.IsTrainingDummy))
            experience.AddExperience(Mathf.CeilToInt(dead.Health.MaxHealth * 0.25f));

        if (loadout.Element == MageElement.Fire && loadout.DeathExplosion && dead.IsBurning)
        {
            Vector2 center = dead.transform.position;
            effects.Play(MageEffectId.Explosion, center, 0.5f);
            GameplayAudio.Play(this, 86, GameplayAudio.Phase.Hit);
            foreach (EnemyHealth enemy in Enemies(center, 1.8f))
                if (enemy != dead.Health) Damage(enemy, 10);
        }
        if (loadout.Element == MageElement.Dark && loadout.Testament && dead.IsCursed)
        {
            EnemyHealth next = Nearest(dead.transform.position, 4f, true);
            if (next != null)
            {
                ApplyDarkCurse(Status(next), transferred: true);
                GameplayAudio.Play(this, 104, GameplayAudio.Phase.Travel);
            }
        }
        dead.Died -= OnEnemyDied;
        tracked.Remove(dead);
        lightHits.Remove(dead);
        darkHits.Remove(dead);
    }

    private void OnDisable()
    {
        if (movement != null) movement.ExternalSpeedMultiplier = 1f;
    }
}
