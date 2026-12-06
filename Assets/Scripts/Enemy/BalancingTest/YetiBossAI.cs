using System.Collections;
using UnityEngine;

namespace BalancingTestEnemies
{
    /// <summary>
    /// Trùm Yeti (map 4). Ba chiêu, không có đòn chém thường:
    ///
    ///   1. Ném viên tuyết          — hồi 6s,  sát thương một lần
    ///   2. Vòng tuyết quanh Player — hồi 12s, né không kịp trong 1s thì đông cứng 2s
    ///   3. Gồng → bão tuyết        — hồi 20s, tăng sát thương của Yeti +50%,
    ///                                phủ bão toàn màn hình, làm chậm Player 50% trong 3s
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class YetiBossAI : MonoBehaviour
    {
        [Header("Tầm")]
        [Tooltip("Trong tầm này mới ném tuyết được.")]
        [SerializeField, Min(1f)] private float throwRange = 9f;

        [Header("Sát thương")]
        [SerializeField, Min(1)] private int snowballDamage = 20;

        [Header("Hồi chiêu (giây)")]
        [SerializeField, Min(0.1f)] private float throwCooldown = 6f;
        [Tooltip("Hồi khi Player ở ngoài tầm gần — ném dồn hơn vì khó trúng.")]
        [SerializeField, Min(0.1f)] private float farThrowCooldown = 4f;
        [SerializeField, Min(0.1f)] private float freezeCooldown = 12f;
        [SerializeField, Min(0.1f)] private float blizzardCooldown = 20f;

        [Header("Chiêu 2 — vòng tuyết")]
        [SerializeField, Min(1f)] private float freezeRadius = 2.2f;
        [Tooltip("Player có 1 giây để chạy ra khỏi vòng.")]
        [SerializeField, Min(0.1f)] private float freezeWarning = 1f;
        [Tooltip("Bị đông cứng 2 giây.")]
        [SerializeField, Min(0.1f)] private float freezeDuration = 2f;

        [Header("Chiêu 3 — bão tuyết")]
        [Tooltip("Player còn 50% tốc độ.")]
        [SerializeField, Range(0.1f, 1f)] private float slowMultiplier = 0.5f;
        [Tooltip("Làm chậm kéo dài 3 giây.")]
        [SerializeField, Min(0.5f)] private float slowDuration = 3f;
        [Tooltip("Gồng bao lâu rồi bão mới ập xuống.")]
        [SerializeField, Min(0.1f)] private float chargeTime = 1f;
        [Tooltip("Bão hiển thị bao lâu.")]
        [SerializeField, Min(0.5f)] private float blizzardVisualTime = 3.5f;
        [Tooltip("Gồng xong thì sát thương Yeti tăng thêm bao nhiêu phần (0.5 = +50%).")]
        [SerializeField, Range(0.1f, 2f)] private float attackBuff = 0.5f;

        [Header("Hiệu ứng")]
        [SerializeField] private Sprite snowballVfx;
        [SerializeField] private Sprite freezeWarningVfx;
        [SerializeField] private Sprite icePrisonVfx;
        [SerializeField] private Sprite snowflakeVfx;
        [SerializeField, Min(0.05f)] private float vfxDuration = 0.6f;

        private EnemyHealth health;
        private Animator animator;
        private SpriteRenderer view;
        private EnemyController movement;

        private Transform player;
        private PlayerHealth playerHealth;

        private float nextThrow;
        private float nextFreeze;
        private float nextBlizzard;
        private int damageBonus;
        private bool busy;
        private int currentState;

        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int WalkState = Animator.StringToHash("Walk");
        private static readonly int ThrowState = Animator.StringToHash("Skill1_Throw");
        private static readonly int FreezeState = Animator.StringToHash("Skill2_FreezeCast");
        private static readonly int BlizzardState = Animator.StringToHash("Skill3_BlizzardCast");

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            animator = GetComponent<Animator>();
            view = GetComponentInChildren<SpriteRenderer>();
            movement = GetComponent<EnemyController>();

            // EnemyMeleeAttack ghi đè animation mỗi frame, giết animation chiêu.
            EnemyMeleeAttack oldMelee = GetComponent<EnemyMeleeAttack>();
            if (oldMelee != null) oldMelee.enabled = false;

            playerHealth = FindFirstObjectByType<PlayerHealth>();
            if (playerHealth != null)
            {
                player = playerHealth.transform;
            }

            // Dừng ĐÚNG ở tầm ném. Trước đây đặt 0,6×throwRange nên Yeti còn cách
            // Player một quãng vẫn bị EnemyController đẩy tới, trong khi AI đã phát
            // animation Idle -> trông như trượt trên map.
            if (movement != null) movement.SetStopDistance(throwRange);
            health.LifeLost += OnLifeLost;
        }

        private void OnDestroy()
        {
            if (health != null) health.LifeLost -= OnLifeLost;
        }

        private void OnLifeLost(int livesLeft)
        {
            nextThrow = nextFreeze = nextBlizzard = 0f;
        }

        private void Update()
        {
            if (player == null || health == null || health.CurrentHealth <= 0) return;

            if (view != null) view.flipX = player.position.x < transform.position.x;

            if (busy) return;

            float distance = Vector2.Distance(transform.position, player.position);

            // Bão hồi lâu nhất nên ưu tiên cao nhất.
            if (Time.time >= nextBlizzard)
            {
                StartCoroutine(Blizzard());
                return;
            }

            if (Time.time >= nextFreeze)
            {
                StartCoroutine(FreezeCast());
                return;
            }

            // Ném tuyết bắn xa TOÀN MAP. Player ở xa thì hồi ngắn hơn (ném dồn hơn).
            if (Time.time >= nextThrow)
            {
                float cooldown = distance > throwRange ? farThrowCooldown : throwCooldown;
                StartCoroutine(ThrowSnowball(cooldown));
                return;
            }

            // Ngoài tầm ném thì vừa đi vừa phát Walk; trong tầm thì đứng Idle.
            // stopDistance đặt = throwRange nên Yeti dừng đúng lúc vào tầm,
            // animation và chuyển động khớp nhau.
            if (distance > throwRange)
            {
                Play(WalkState);
                return;
            }

            Play(IdleState);
        }

        // ---- Chiêu 1: ném một viên tuyết ----
        private IEnumerator ThrowSnowball(float cooldown)
        {
            busy = true;
            nextThrow = Time.time + cooldown;
            SetMovement(false);
            Play(ThrowState);

            yield return new WaitForSeconds(0.4f);

            if (player != null)
            {
                Vector3 from = MouthPosition();
                ShowVfx(from, snowballVfx, 0.5f);

                var go = new GameObject("YetiSnowball");

                go.transform.SetParent(transform.parent, true);
                go.transform.position = from;

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = snowballVfx;
                sr.sortingOrder = 20;

                go.AddComponent<YetiSnowball>().Launch(
                    from, player.position, snowballDamage + damageBonus);
            }

            yield return new WaitForSeconds(0.4f);
            SetMovement(true);
            busy = false;
            currentState = 0;
        }

        // ---- Chiêu 2: vòng tuyết quanh Player ----
        private IEnumerator FreezeCast()
        {
            busy = true;
            nextFreeze = Time.time + freezeCooldown;
            SetMovement(false);
            Play(FreezeState);

            yield return new WaitForSeconds(0.4f);

            if (player != null)
            {
                var go = new GameObject("YetiFreezeZone");
                go.transform.SetParent(transform.parent, true);
                go.transform.position = player.position;

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = freezeWarningVfx;
                sr.sortingOrder = 90;

                // Sprite cảnh báo phủ đúng đường kính vòng.
                if (freezeWarningVfx != null)
                {
                    float size = freezeWarningVfx.bounds.size.x;
                    if (size > 0.0001f)
                        go.transform.localScale = Vector3.one * (freezeRadius * 2f / size);
                }

                go.AddComponent<YetiFreezeZone>().Setup(
                    player.position, freezeRadius, freezeWarning, freezeDuration,
                    icePrisonVfx);
            }

            yield return new WaitForSeconds(0.4f);
            SetMovement(true);
            busy = false;
            currentState = 0;
        }

        // ---- Chiêu 3: gồng → bão tuyết ----
        private IEnumerator Blizzard()
        {
            busy = true;
            nextBlizzard = Time.time + blizzardCooldown;
            SetMovement(false);
            Play(BlizzardState);

            // Gồng: Player còn 1 giây để né ra xa.
            yield return new WaitForSeconds(chargeTime);

            // Tăng sát thương cho các đòn sau.
            damageBonus = Mathf.RoundToInt(snowballDamage * attackBuff);

            // Làm chậm Player 50% trong 3 giây.
            if (playerHealth != null)
            {
                playerHealth.ApplyCombatSlow(slowMultiplier, slowDuration);
            }

            // Bão phủ toàn màn hình: dùng animation từ sprite sheet nếu tool đã chạy.
            StartCoroutine(SpawnBlizzard());

            yield return new WaitForSeconds(0.4f);
            SetMovement(true);
            busy = false;
            currentState = 0;
        }

        /// <summary>
        /// Tạo bão tuyết phủ toàn map. Hình do YetiBlizzard tự vẽ bằng code:
        /// lớp sương + hạt tuyết lớn/nhỏ rơi chéo. Không cần asset nào.
        /// </summary>
        private IEnumerator SpawnBlizzard()
        {
            float centerX = transform.position.x;
            const float halfW = 17f, halfH = 10f;
            MapManager map = FindFirstObjectByType<MapManager>();
            if (map != null && map.CurrentSettings != null)
            {
                centerX = map.CurrentSettings.centerX;
            }

            var go = new GameObject("YetiBlizzard");

            go.transform.SetParent(transform.parent, true);
            go.AddComponent<YetiBlizzard>().Setup(
                blizzardVisualTime, centerX, halfW, halfH);

            yield break;
        }

        private void SetMovement(bool on)
        {
            if (movement != null) movement.enabled = on;
        }

        private void Play(int state)
        {
            if (currentState == state) return;
            currentState = state;
            if (animator != null) animator.Play(state, 0, 0f);
        }

        // Miệng Yeti: sprite pivot ở chân, cộng chiều cao từ đất.
        private Vector3 MouthPosition()
        {
            float scale = Mathf.Abs(transform.lossyScale.x);
            if (scale < 0.0001f) scale = 1f;

            Vector2 toPlayer = player != null
                ? (Vector2)player.position - (Vector2)transform.position
                : (Vector2)transform.right;
            Vector2 dir = toPlayer.sqrMagnitude > 0.0001f ? toPlayer.normalized : Vector2.right;

            return transform.position
                   + (Vector3)(dir * (0.5f * scale))
                   + Vector3.up * (1.6f * scale);
        }

        private void ShowVfx(Vector3 position, Sprite sprite, float scale)
        {
            if (sprite == null) return;
            var go = new GameObject("VFX_" + sprite.name);
            go.transform.SetParent(transform.parent, true);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 100;
            Destroy(go, vfxDuration);
        }
    }
}
