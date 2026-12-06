using System.Collections;
using UnityEngine;

namespace BalancingTestEnemies
{
    /// <summary>
    /// Trùm Xương khô cầm kiếm (map 2). Di chuyển và chém cơ bản do
    /// EnemyController + EnemyMeleeAttack lo; script này thêm 3 chiêu đặc biệt:
    ///
    ///   1. Lướt tới áp sát      — hồi 8s
    ///   2. Xoay kiếm vòng tròn  — hồi 10s
    ///   3. Nhảy tới rồi gầm     — hồi 14s
    ///
    /// Chiêu 1 là mặc định: dùng được bất cứ lúc nào, kể cả khi 2 chiêu kia
    /// chưa hồi xong. Các chiêu còn lại chỉ dùng khi đã hồi.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class SkeletonBossAI : MonoBehaviour
    {
        [Header("Tầm")]
        [Tooltip("Xa hơn mức này thì mới dùng chiêu lướt/nhảy.")]
        [SerializeField, Min(0.5f)] private float approachRange = 4f;
        [Tooltip("Bán kính chiêu xoay kiếm.")]
        [SerializeField, Min(0.5f)] private float spinRadius = 2.2f;
        [Tooltip("Bán kính sóng gầm.")]
        [SerializeField, Min(0.5f)] private float roarRadius = 3f;

        [Header("Sát thương")]
        [SerializeField, Min(1)] private int dashDamage = 20;
        [SerializeField, Min(1)] private int spinDamage = 30;
        [SerializeField, Min(1)] private int roarDamage = 35;

        [Header("Hồi chiêu (giây)")]
        [SerializeField, Min(0.1f)] private float dashCooldown = 8f;
        [SerializeField, Min(0.1f)] private float spinCooldown = 10f;
        [SerializeField, Min(0.1f)] private float roarCooldown = 14f;

        [Header("Chuyển động")]
        [Tooltip("Tốc độ lướt, unit/giây.")]
        [SerializeField, Min(1f)] private float dashSpeed = 10f;
        [Tooltip("Thời gian lướt.")]
        [SerializeField, Min(0.05f)] private float dashDuration = 0.25f;

        [Header("Hiệu ứng (VFX)")]
        [SerializeField] private Sprite spinVfx;
        [SerializeField] private Sprite roarVfx;
        [SerializeField] private Sprite dashVfx;
        [Tooltip("Bao lâu thì tắt hiệu ứng sau khi hiện.")]
        [SerializeField, Min(0.05f)] private float vfxDuration = 0.5f;

        private EnemyHealth health;
        private Animator animator;
        private Rigidbody2D body;
        private SpriteRenderer view;
        private EnemyController movement;

        private Transform player;
        private PlayerHealth playerHealth;

        private float nextDash;
        private float nextSpin;
        private float nextRoar;
        private float nextMelee;
        private bool busy;

        [Header("Chém thường")]
        [SerializeField, Min(0.5f)] private float meleeRange = 1.4f;
        [SerializeField, Min(1)] private int meleeDamage = 25;
        [SerializeField, Min(0.2f)] private float meleeCooldown = 1.6f;

        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int WalkState = Animator.StringToHash("Walk");
        private static readonly int AttackState = Animator.StringToHash("Attack");
        private static readonly int DashState = Animator.StringToHash("Dash");
        private static readonly int SpinState = Animator.StringToHash("SpinSlash");
        private static readonly int JumpState = Animator.StringToHash("Jump");
        private static readonly int RoarState = Animator.StringToHash("Roar");

        private int currentState;

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            animator = GetComponent<Animator>();
            body = GetComponent<Rigidbody2D>();
            view = GetComponentInChildren<SpriteRenderer>();
            movement = GetComponent<EnemyController>();

            // Không dùng EnemyMeleeAttack: nó ghi đè animation mỗi frame và giết
            // animation chiêu của trùm. Boss tự lo cả chém thường lẫn chiêu.
            EnemyMeleeAttack oldMelee = GetComponent<EnemyMeleeAttack>();
            if (oldMelee != null) oldMelee.enabled = false;

            PlayerHealth found = FindFirstObjectByType<PlayerHealth>();
            GameObject playerObject = found != null ? found.gameObject : null;
            if (playerObject != null)
            {
                player = playerObject.transform;
                playerHealth = playerObject.GetComponent<PlayerHealth>();
            }

            if (movement != null) movement.SetStopDistance(meleeRange);

            // Mất 1 mạng: reset hồi chiêu để mạng sau đánh ngay, không phải chờ.
            health.LifeLost += OnLifeLost;
        }

        private void OnDestroy()
        {
            if (health != null) health.LifeLost -= OnLifeLost;
        }

        private void OnLifeLost(int livesLeft)
        {
            nextDash = 0f;
            nextSpin = 0f;
            nextRoar = 0f;
            nextMelee = 0f;
        }

        private void Update()
        {
            if (player == null || health == null || health.CurrentHealth <= 0)
            {
                return;
            }

            if (view != null)
            {
                view.flipX = player.position.x < transform.position.x;
            }

            if (busy)
            {
                return;
            }

            float distance = Vector2.Distance(transform.position, player.position);

            // Ngoài tầm chiêu thì để EnemyController tự đuổi, chạy animation Walk.
            if (distance > approachRange)
            {
                Play(WalkState);
                return;
            }

            // Chọn chiêu: ưu tiên chiêu hồi lâu; nhiều chiêu cùng sẵn sàng thì ngẫu nhiên.
            if (Time.time >= nextRoar && Random.value < 0.5f)
            {
                StartCoroutine(Roar());
                return;
            }
            if (Time.time >= nextSpin && Random.value < 0.5f)
            {
                StartCoroutine(SpinSlash());
                return;
            }
            if (Time.time >= nextDash && distance > meleeRange * 1.5f)
            {
                StartCoroutine(Dash());
                return;
            }

            // Trong tầm chém thì chém thường.
            if (distance <= meleeRange)
            {
                if (Time.time >= nextMelee) StartCoroutine(MeleeAttack());
                else Play(IdleState);
                return;
            }

            Play(WalkState);
        }

        // ---- Chém thường ----
        private IEnumerator MeleeAttack()
        {
            busy = true;
            nextMelee = Time.time + meleeCooldown;
            Play(AttackState);

            yield return new WaitForSeconds(0.35f);

            if (player != null && playerHealth != null &&
                Vector2.Distance(transform.position, player.position) <= meleeRange)
            {
                playerHealth.TakeCombatDamage(meleeDamage, transform.position);
            }

            yield return new WaitForSeconds(0.2f);
            busy = false;
            currentState = 0;
        }

        // ---- Chiêu 1: lướt tới áp sát ----
        private IEnumerator Dash()
        {
            busy = true;
            nextDash = Time.time + dashCooldown;
            SetMovement(false);
            Play(DashState);
            ShowVfx(dashVfx, 1f);

            Vector2 direction = ((Vector2)player.position - body.position).normalized;
            float elapsed = 0f;

            while (elapsed < dashDuration)
            {
                body.MovePosition(BalancingMapBoundary.ClampIfBound(body, body.position + direction * (dashSpeed * Time.fixedDeltaTime)));

                // Trúng Player trong lúc lướt thì gây sát thương một lần.
                if (playerHealth != null &&
                    Vector2.Distance(body.position, player.position) <= 1.3f)
                {
                    playerHealth.TakeCombatDamage(dashDamage, transform.position);
                    break;
                }

                elapsed += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }

            SetMovement(true);
            busy = false;
        }

        // ---- Chiêu 2: xoay kiếm vòng tròn ----
        private IEnumerator SpinSlash()
        {
            busy = true;
            nextSpin = Time.time + spinCooldown;
            SetMovement(false);
            Play(SpinState);

            yield return new WaitForSeconds(0.45f);
            ShowVfx(spinVfx, spinRadius * 0.85f);

            if (player != null && playerHealth != null &&
                Vector2.Distance(transform.position, player.position) <= spinRadius)
            {
                playerHealth.TakeCombatDamage(spinDamage, transform.position);
            }

            yield return new WaitForSeconds(0.35f);

            SetMovement(true);
            busy = false;
        }

        // ---- Chiêu 3: nhảy tới rồi gầm ----
        private IEnumerator Roar()
        {
            busy = true;
            nextRoar = Time.time + roarCooldown;
            SetMovement(false);

            // Nhảy: nhích về phía Player rồi gầm.
            Play(JumpState);
            Vector2 from = body.position;
            Vector2 to = Vector2.MoveTowards(from, player.position, 2.5f);

            float t = 0f;
            while (t < 0.45f)
            {
                t += Time.deltaTime;
                body.MovePosition(BalancingMapBoundary.ClampIfBound(body, Vector2.Lerp(from, to, t / 0.45f)));
                yield return null;
            }

            Play(RoarState);
            yield return new WaitForSeconds(0.3f);
            ShowVfx(roarVfx, roarRadius * 0.75f);

            // Sóng gầm: trúng nếu Player còn trong bán kính.
            if (player != null && playerHealth != null &&
                Vector2.Distance(transform.position, player.position) <= roarRadius)
            {
                playerHealth.TakeCombatDamage(roarDamage, transform.position);
            }

            yield return new WaitForSeconds(0.5f);

            SetMovement(true);
            busy = false;
        }

        private void SetMovement(bool on)
        {
            if (movement != null) movement.enabled = on;
        }

        // Hiện hiệu ứng tại vị trí trùm rồi tự tắt. Tạo object con nên đi theo
        // trùm nếu nó di chuyển, và tự mất khi trùm chết.
        private void ShowVfx(Sprite sprite, float scale = 1f)
        {
            if (sprite == null) return;

            var go = new GameObject("VFX_" + sprite.name);

            go.transform.SetParent(transform.parent, true);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localScale = Vector3.one * scale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 100;   // vẽ đè lên quái và nền

            Destroy(go, vfxDuration);
        }

        // Chỉ gọi Play khi đổi state, gọi mỗi frame sẽ reset animation về frame 0.
        private void Play(int state)
        {
            if (currentState == state) return;
            currentState = state;
            if (animator != null) animator.Play(state, 0, 0f);
        }
    }
}
