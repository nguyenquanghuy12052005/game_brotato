using System;
using UnityEngine;

// Quản lý các trạng thái nguyên tố và khống chế từ kỹ năng Pháp sư trên mỗi quái (gắn cùng EnemyHealth).
// Xử lý sát thương theo thời gian (thiêu đốt, nguyền rủa), tích ấn băng để đóng băng, lực hút trọng lực và dừng thời gian.
[RequireComponent(typeof(EnemyHealth))]
public sealed class MageEnemyStatus : MonoBehaviour
{
    // ======================== Trạng thái Runtime ========================
    private EnemyHealth health;
    private MageEffectLibrary effects;
    private MageEffectPlayer burnEffect;
    private MageEffectPlayer curseEffect;
    private CharacterProgressionTest integratedCoreStats;
    private SpriteRenderer iceMark;
    private int iceMarkFromFrame, iceMarkToFrame;
    private float iceMarkGrowthStart;
    private float burnUntil, burnDamage, burnProgress;
    private float curseUntil, curseDamage, curseProgress, curseSlow, curseDamageReduction;
    private float chillUntil, chillSlow, iceMarksUntil;
    private float gravityUntil, gravitySlow, dazzleUntil;
    private Vector2 gravityCenter;
    private float gravityPullUntil, gravityPullSpeed;
    private float frozenUntil, stoppedUntil;
    private int iceMarks, coldFocusStacks, pendingDamage;

    // ======================== Thuộc tính trạng thái & Hệ số ========================
    public event Action<MageEnemyStatus> Died;
    public EnemyHealth Health => health;
    public bool IsBoss => GetComponent<MageBossMarker>() != null;
    public bool IsBurning => Time.time < burnUntil;
    public bool IsCursed => Time.time < curseUntil;
    public bool IsChilled => Time.time < chillUntil;
    public bool IsFrozen => Time.time < frozenUntil;
    public int ColdFocusStacks => Time.time < chillUntil ? coldFocusStacks : 0;

    // Tính hệ số tốc độ di chuyển hiện tại; lấy mức làm chậm lớn nhất thay vì cộng dồn tuyến tính.
    public float MoveMultiplier
    {
        get
        {
            // NOTE: Boss miễn nhiễm mọi khống chế làm chậm, đóng băng và dừng thời gian.
            if (IsBoss) return 1f;
            if (IsFrozen || Time.time < stoppedUntil) return 0f;
            float slow = 0f;
            if (IsChilled) slow = Mathf.Max(slow, chillSlow);
            if (IsCursed) slow = Mathf.Max(slow, curseSlow);
            if (Time.time < gravityUntil) slow = Mathf.Max(slow, gravitySlow);
            return Mathf.Clamp01(1f - slow);
        }
    }
    // Tính hệ số sát thương quái gây ra sau khi bị làm yếu bởi nguyền rủa hoặc chói sáng.
    public float OutgoingDamageMultiplier
    {
        get
        {
            if (!IsBoss && (IsFrozen || Time.time < stoppedUntil)) return 0f;
            float reduction = IsCursed ? curseDamageReduction : 0f;
            if (Time.time < dazzleUntil) reduction = Mathf.Max(reduction, 0.25f);
            return Mathf.Clamp01(1f - reduction);
        }
    }
    public Vector2 GravityVelocity => !IsBoss && Time.time < gravityPullUntil
        ? (gravityCenter - (Vector2)transform.position).normalized * gravityPullSpeed : Vector2.zero;

    // ======================== Unity Lifecycle ========================
    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        health.Died += OnHealthDied;
    }

    // Gán thư viện hiệu ứng hình ảnh để hiển thị VFX thiêu đốt, nguyền rủa và băng giá.
    public void SetEffects(MageEffectLibrary library) { effects = library; }
    // Gán bộ chỉ số tiến trình tích hợp để scale sát thương phép theo cấp/chuyên nhánh của người chơi.
    public void SetIntegratedCoreStats(CharacterProgressionTest stats) => integratedCoreStats = stats;

    private void Update()
    {
        float now = Time.time;
        UpdateIceMarkAnchor();
        // NOTE: Sát thương dồn trong thời gian bị dừng chỉ phát nổ trừ HP thật khi hết hiệu ứng dừng thời gian.
        if (now >= stoppedUntil && pendingDamage > 0)
        {
            int damage = pendingDamage;
            pendingDamage = 0;
            health.TakeDamage(damage);
            if (health.CurrentHealth <= 0) return;
        }

        // NOTE: Tích lũy sát thương dạng float trước khi ép kiểu int để không bị mất sát thương ở FPS cao.
        if (IsBurning)
        {
            burnProgress += burnDamage * Time.deltaTime;
            int damage = Mathf.FloorToInt(burnProgress);
            if (damage > 0) { burnProgress -= damage; TakeMagicDamage(damage); }
        }
        else { burnProgress = 0f; RemoveEffect(ref burnEffect); }

        if (IsCursed)
        {
            curseProgress += curseDamage * Time.deltaTime;
            int damage = Mathf.FloorToInt(curseProgress);
            if (damage > 0) { curseProgress -= damage; TakeMagicDamage(damage); }
        }
        else { curseProgress = 0f; RemoveEffect(ref curseEffect); }

        if (now >= iceMarksUntil && iceMarks > 0) { iceMarks = 0; RemoveIceMark(); }
        if (iceMark != null && iceMarks == 0 && !IsFrozen) RemoveIceMark();
        if (iceMark != null && iceMark.sprite != null && effects != null)
        {
            float growth = Mathf.Clamp01((now - iceMarkGrowthStart) / 0.25f);
            int frame = Mathf.RoundToInt(Mathf.Lerp(iceMarkFromFrame, iceMarkToFrame, growth));
            iceMark.sprite = effects.GetFrame(MageEffectId.Freeze, frame);
        }
        if (now >= chillUntil) coldFocusStacks = 0;
    }

    // ======================== Sát thương & Hiệu ứng nguyên tố ========================
    // Gây sát thương phép sau khi nhân hệ số chỉ số nhân vật; nếu đang dừng thời gian thì dồn sát thương lại.
    public void TakeMagicDamage(int damage)
    {
        if (damage <= 0 || health.CurrentHealth <= 0) return;
        if (integratedCoreStats != null) damage = integratedCoreStats.ScaleCoreDamage(damage);
        if (!IsBoss && Time.time < stoppedUntil) pendingDamage += damage;
        else health.TakeDamage(damage);
    }

    // Áp hiệu ứng thiêu đốt; giữ DPS cao hơn nếu đang cháy và làm mới thời gian tồn tại.
    public void ApplyBurn(float damagePerSecond, float duration)
    {
        if (health.CurrentHealth <= 0) return;
        burnDamage = Mathf.Max(burnDamage, damagePerSecond);
        burnUntil = Time.time + duration;
        if (burnEffect == null && effects != null)
            burnEffect = effects.Play(MageEffectId.Burn, transform.position, 0.75f, transform, 15);
    }

    // Áp hiệu ứng nguyền rủa: gây sát thương theo giây, làm chậm và giảm sát thương quái gây ra.
    public void ApplyCurse(float damagePerSecond, float duration, float slow, float damageReduction)
    {
        if (health.CurrentHealth <= 0) return;
        curseDamage = Mathf.Max(curseDamage, damagePerSecond);
        curseSlow = Mathf.Max(curseSlow, slow);
        curseDamageReduction = Mathf.Max(curseDamageReduction, damageReduction);
        curseUntil = Time.time + duration;
        if (curseEffect == null && effects != null)
            curseEffect = effects.Play(MageEffectId.Curse, transform.position, 0.85f, transform, 16);
    }

    // Gây trúng đòn hệ Băng: làm chậm, cộng dồn ấn băng và kích hoạt đóng băng khi đủ 6 ấn (trả về true nếu đóng băng).
    public bool ApplyIceHit(float slow, float slowDuration, float freezeDuration, bool focus)
    {
        if (IsBoss || IsFrozen || health.CurrentHealth <= 0) return false;
        chillSlow = Mathf.Max(chillSlow, slow);
        chillUntil = Time.time + slowDuration;
        iceMarksUntil = Time.time + 6f;
        iceMarks++;
        if (focus) coldFocusStacks = Mathf.Min(2, coldFocusStacks + 1);
        if (iceMarks < 6) { ShowIceMark(); return false; }

        iceMarks = 0;
        coldFocusStacks = 0;
        frozenUntil = Time.time + freezeDuration;
        ShowFrozenIceMark();
        return true;
    }

    // Cộng thêm 1 ấn băng nhưng giới hạn tối đa 5 ấn để không tự kích hoạt đóng băng từ hiệu ứng phụ.
    public void AddIceMark(float slow, float duration)
    {
        if (IsBoss || IsFrozen || health.CurrentHealth <= 0) return;
        chillSlow = Mathf.Max(chillSlow, slow);
        chillUntil = Time.time + duration;
        iceMarksUntil = Time.time + 6f;
        iceMarks = Mathf.Min(5, iceMarks + 1);
        ShowIceMark();
    }

    public void SetGravitySlow(float slow) { if (!IsBoss) { gravitySlow = slow; gravityUntil = Time.time + 0.15f; } }
    public void SetGravityPull(Vector2 center, float speed)
    {
        if (IsBoss) return;
        gravityCenter = center;
        gravityPullSpeed = Mathf.Max(0f, speed);
        gravityPullUntil = Time.time + 0.15f;
    }
    public void SetDazzled() { if (!IsBoss) dazzleUntil = Time.time + 0.3f; }
    public void StopTime(float duration) { if (!IsBoss) stoppedUntil = Mathf.Max(stoppedUntil, Time.time + duration); }

    // ======================== Hiển thị băng giá & Helpers ========================
    // Cập nhật sprite khối băng lớn dần theo số ấn băng hiện có.
    private void ShowIceMark()
    {
        if (effects == null) return;
        EnsureIceMark();
        // Stay on the same growing ice shell instead of showing a separate
        // small glyph before the enemy is frozen.
        int[] formationFrames = { 30, 31, 32, 33, 34 };
        iceMarkFromFrame = iceMark.sprite == null ? 0 : iceMarkToFrame;
        iceMarkToFrame = formationFrames[Mathf.Clamp(iceMarks - 1, 0, 4)];
        iceMarkGrowthStart = Time.time;
        iceMark.sprite = effects.GetFrame(MageEffectId.Freeze, iceMarkFromFrame);
        iceMark.transform.localScale = Vector3.one * (1.05f + 0.14f * iceMarks);
    }

    private void ShowFrozenIceMark()
    {
        if (effects == null) { RemoveIceMark(); return; }
        EnsureIceMark();
        iceMark.sprite = effects.GetFrame(MageEffectId.Freeze, 34);
        iceMark.transform.localScale = Vector3.one * 1.75f;
        iceMark.sortingOrder = 17;
        iceMarkFromFrame = iceMarkToFrame = 34;
        iceMarkGrowthStart = Time.time;
    }

    private void EnsureIceMark()
    {
        if (iceMark != null) return;
        var child = new GameObject("Ice Freeze Progress");
        child.transform.SetParent(transform, false);
        iceMark = child.AddComponent<SpriteRenderer>();
        iceMark.sortingOrder = 16;
        UpdateIceMarkAnchor();
    }

    // Cập nhật vị trí neo của khối băng luôn nằm ở chân quái.
    private void UpdateIceMarkAnchor()
    {
        if (iceMark == null) return;
        SpriteRenderer enemyRenderer = GetComponent<SpriteRenderer>();
        if (enemyRenderer == null) enemyRenderer = GetComponentInChildren<SpriteRenderer>();
        if (enemyRenderer == null) return;

        Vector3 feet = transform.InverseTransformPoint(new Vector3(
            enemyRenderer.bounds.center.x, enemyRenderer.bounds.min.y, transform.position.z));
        iceMark.transform.localPosition = new Vector3(0f, feet.y, 0f);
    }

    private void RemoveIceMark()
    {
        if (iceMark != null)
        {
            // Hide it immediately so expired marks disappear before Unity's
            // end-of-frame Destroy cleanup.
            iceMark.enabled = false;
            Destroy(iceMark.gameObject);
        }
        iceMark = null;
    }

    private void RemoveEffect(ref MageEffectPlayer effect)
    {
        if (effect != null) Destroy(effect.gameObject);
        effect = null;
    }

    private void OnHealthDied(EnemyHealth _) { Died?.Invoke(this); }
    private void OnDestroy()
    {
        // NOTE: Hủy đăng ký event khỏi EnemyHealth để tránh memory leak hoặc callback khi component đã bị hủy.
        if (health != null) health.Died -= OnHealthDied;
    }
}
