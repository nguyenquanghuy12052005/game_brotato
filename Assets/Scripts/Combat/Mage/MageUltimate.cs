using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Quản lý 3 chiêu cuối (Ultimate) của Pháp sư: Ngưng đọng thời gian (TimeStop), Mưa sao băng (StarFall) và Cầu bí thuật (ArcaneOrb).
// Gắn cùng component MageCombat trên object Player.
[RequireComponent(typeof(MageCombat))]
public sealed class MageUltimate : MonoBehaviour
{
    // ======================== Trạng thái Runtime ========================
    private MageCombat combat;
    private MageAim aim;
    private PlayerHealth health;
    private float nextUse;
    private bool chargingOrb;
    private int orbCharge;
    private MageEffectPlayer orbVisual;
    private Coroutine orbTimer;

    public float Remaining => Mathf.Max(0f, nextUse - Time.time);
    public int OrbCharge => orbCharge;
    internal bool IsChargingOrb => chargingOrb;

    // ======================== Unity Lifecycle & Kích hoạt ========================
    // Đặt lại toàn bộ trạng thái chiêu cuối và hủy cầu đang tích tụ khi reset ở scene preview.
    public void ResetPreviewUltimate()
    {
        chargingOrb = false;
        orbCharge = 0;
        if (orbTimer != null) StopCoroutine(orbTimer);
        if (orbVisual != null) Destroy(orbVisual.gameObject);
        orbTimer = null;
        orbVisual = null;
        nextUse = 0f;
    }

    private void Awake()
    {
        combat = GetComponent<MageCombat>();
        aim = GetComponent<MageAim>();
        health = GetComponent<PlayerHealth>();
    }

    private void Update()
    {
        if (combat.Integrated || health.CurrentHealth <= 0 || Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;
        if (combat.Progression.IsChoosing || !combat.Progression.CanUseUltimate) return;
        TryCast();
    }

    // Kích hoạt chiêu cuối theo nhánh đang chọn hoặc phóng cầu ArcaneOrb sớm nếu đang tích tụ.
    internal bool TryCast()
    {
        if (health.CurrentHealth <= 0) return false;
        // NOTE: Khi ArcaneOrb đang tích tụ, nhấn kích hoạt lần nữa sẽ phóng cầu ngay thay vì kiểm tra cooldown.
        if (chargingOrb) { ReleaseOrb(); return true; }
        if (Time.time < nextUse) return false;
        switch (combat.Loadout.Ultimate)
        {
            case MageUltimateKind.TimeStop: StartCoroutine(TimeStop()); break;
            case MageUltimateKind.StarFall: StartCoroutine(StarFall()); break;
            case MageUltimateKind.ArcaneOrb: StartOrb(); break;
        }
        return true;
    }

    // Ghi nhận một lần đánh trúng để tích thêm năng lượng cho ArcaneOrb (tối đa 6 điểm -> 2 + 6 = 8 tên lửa).
    public void NotifyHit()
    {
        if (chargingOrb) orbCharge = Mathf.Min(6, orbCharge + 1);
    }

    // ======================== Chiêu cuối: TimeStop & StarFall ========================
    // Ngưng đọng toàn bộ quái hiện có trên màn hình trong 3 giây; sát thương tích lũy sẽ bung ra khi hết hiệu lực.
    private IEnumerator TimeStop()
    {
        GameplayAudio.Play(this, 105);
        combat.Effects.Play(MageEffectId.TimeStop, transform.position, 1.4f);
        foreach (EnemyHealth enemy in FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
            combat.Status(enemy)?.StopTime(3f);
        nextUse = Time.time + GameplayProgressionRules.MageTimeStopCooldown;
        yield return new WaitForSeconds(3f);
        GameplayAudio.Play(this, 105, GameplayAudio.Phase.End);
        // Queued spell damage is applied by MageEnemyStatus when the stop ends.
    }

    // Gọi mưa sao băng tại vị trí con trỏ chuột (tầm tối đa 8 đơn vị).
    private IEnumerator StarFall()
    {
        return StarFallAt(aim.PointAtMouse(8f));
    }

    // Triệu hồi 5 đợt sao băng rơi xuống quanh tâm (ưu tiên bám theo quái gần tâm trong bán kính 3).
    private IEnumerator StarFallAt(Vector2 center)
    {
        GameplayAudio.Play(this, 106, GameplayAudio.Phase.Windup);
        MageEffectPlayer marker = combat.Effects.Play(MageEffectId.RuneCircle, center, 1.5f);
        nextUse = Time.time + GameplayProgressionRules.MageStarFallCooldown;
        for (int i = 0; i < 5; i++)
        {
            EnemyHealth target = combat.Nearest(center, 3f);
            Vector2 impact = target != null ? (Vector2)target.transform.position : center;
            combat.Effects.Play(MageEffectId.StarFall, impact, 0.9f);
            GameplayAudio.Play(this, 106, GameplayAudio.Phase.Hit);
            foreach (EnemyHealth enemy in combat.Enemies(impact, 1f)) combat.Damage(enemy, 12);
            yield return new WaitForSeconds(0.4f);
        }
        if (marker != null) Destroy(marker.gameObject);
    }

    // ======================== Chiêu cuối: ArcaneOrb ========================
    // Bắt đầu tụ cầu bí thuật trên đầu nhân vật; tự động phóng sau 8 giây nếu người chơi không kích hoạt sớm.
    private void StartOrb()
    {
        GameplayAudio.Play(this, 107);
        chargingOrb = true;
        orbCharge = 0;
        orbVisual = combat.Effects.Play(MageEffectId.ArcaneOrb,
            transform.position + Vector3.up * 0.9f, 0.8f, transform);
        if (orbVisual != null) orbVisual.SetAnimationSpeed(0.55f);
        orbTimer = StartCoroutine(ReleaseAfterTimeout());
    }

    private IEnumerator ReleaseAfterTimeout()
    {
        yield return new WaitForSeconds(8f);
        ReleaseOrb();
    }

    // Phóng cầu bí thuật tạo hiệu ứng nổ và bắn ra (2 + orbCharge) tên lửa tự đuổi mục tiêu.
    private void ReleaseOrb()
    {
        if (!chargingOrb) return;
        GameplayAudio.Play(this, 107, GameplayAudio.Phase.Travel);
        chargingOrb = false;
        if (orbTimer != null) StopCoroutine(orbTimer);
        if (orbVisual != null) Destroy(orbVisual.gameObject);
        MageEffectPlayer burst = combat.Effects.Play(MageEffectId.ArcaneOrb,
            transform.position + Vector3.up * 0.9f, 1.7f);
        if (burst != null)
        {
            burst.Grow(burst.transform.localScale.x * 0.65f, burst.transform.localScale.x, 0.8f);
            burst.SetAnimationSpeed(0.55f);
            Destroy(burst.gameObject, 1.2f);
        }
        int count = 2 + orbCharge;
        for (int i = 0; i < count; i++)
        {
            EnemyHealth target = combat.Nearest(transform.position, 8f);
            if (target == null) break;
            Vector2 direction = ((Vector2)target.transform.position - (Vector2)transform.position).normalized;
            combat.Projectile(MageEffectId.ArcaneMissiles, aim.CastPoint, direction,
                target, 5f, 4f, enemy =>
                {
                    GameplayAudio.Play(this, 107, GameplayAudio.Phase.Hit);
                    combat.Damage(enemy, 12);
                }, 1.25f);
        }
        nextUse = Time.time + GameplayProgressionRules.MageArcaneOrbCooldown;
    }
}
