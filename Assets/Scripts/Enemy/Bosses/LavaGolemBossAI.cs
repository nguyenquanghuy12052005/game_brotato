using System.Collections;
using UnityEngine;

namespace BalancingTestEnemies
{
    // AI điều khiển trùm Lava Golem (map 3, 3 mạng) gắn trên prefab boss.
    // Gồm 3 chiêu: (1) Phun lửa hình nón (đòn chủ lực), (2) Hồi máu một lần mỗi mạng khi dưới ngưỡng HP,
    // và (3) Ném cầu lửa tầm xa vỡ thành mảnh nhỏ + hố dung nham.
    [RequireComponent(typeof(EnemyHealth))]
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class LavaGolemBossAI : MonoBehaviour
    {
        // ======================== Cấu hình Inspector ========================
        [Header("Tầm")]
        [Tooltip("Chiều dài cú khạc lửa (cũng là tầm sát thương).")]
        [SerializeField, Min(1f)] private float coneLength = 8f;
        [Tooltip("Hồi chiêu khạc lửa.")]
        [SerializeField, Min(0.1f)] private float coneCooldown = 4f;
        [Tooltip("Ngoài tầm khạc lửa và trong tầm này thì ném cầu lửa (chiêu xa).")]
        [SerializeField, Min(2f)] private float throwRange = 14f;
        [Tooltip("Hồi chiêu ném cầu lửa.")]
        [SerializeField, Min(0.1f)] private float throwCooldown = 6f;

        [Header("Sát thương")]
        [Tooltip("Sát thương gây ra khi Player dính luồng phun lửa hình nón.")]
        [SerializeField, Min(1)] private int coneDamage = 40;
        [Tooltip("Sát thương tham chiếu cho chiêu ném cầu lửa.")]
        [SerializeField, Min(1)] private int throwDamage = 25;

        [Header("Hồi chiêu (giây)")]
        [Tooltip("Thời gian hồi chiêu tối thiểu của kỹ năng hồi máu (giây).")]
        [SerializeField, Min(0.1f)] private float healCooldown = 15f;


        [Header("Hồi máu")]
        [Tooltip("Chỉ hồi khi máu dưới tỉ lệ này.")]
        [SerializeField, Range(0.1f, 1f)] private float healThreshold = 0.6f;
        [Tooltip("Hồi bao nhiêu phần trăm máu tối đa.")]
        [SerializeField, Range(0.05f, 1f)] private float healAmount = 0.3f;

        [Header("Hiệu ứng")]
        [Tooltip("Sprite luồng lửa dùng cho chiêu phun lửa hình nón.")]
        [SerializeField] private Sprite coneVfx;
        [Tooltip("Sprite hiệu ứng khi boss kích hoạt chiêu hồi máu.")]
        [SerializeField] private Sprite healVfx;
        [Tooltip("Sprite cầu lửa lớn khi ném và hiệu ứng tụ ở tay.")]
        [SerializeField] private Sprite fireballVfx;
        [Tooltip("Sprite cầu lửa nhỏ bắn toả ra khi cầu lửa lớn nổ.")]
        [SerializeField] private Sprite smallBallSprite;
        [Tooltip("Sprite hố dung nham để lại sau khi cầu lửa nổ.")]
        [SerializeField] private Sprite lavaPoolSprite;
        [Tooltip("Thời gian tồn tại của hiệu ứng VFX (giây).")]
        [SerializeField, Min(0.05f)] private float vfxDuration = 1.0f;

        [Header("Vị trí miệng")]
        [Tooltip("Miệng Golem, toạ độ LOCAL (tự nhân scale 2 khi dùng). " +
                 "X = nhô về phía Player, Y = cao từ mặt đất lên.")]
        [SerializeField] private Vector2 mouthOffset = new Vector2(0.45f, 1.45f);

        [Header("Tay ném cầu lửa")]
        [Tooltip("Toạ độ local từ chân tới bàn tay đưa ra trước trong pose ném.")]
        [SerializeField] private Vector2 throwHandOffset = new Vector2(0.92f, 1.45f);

        // ======================== Trạng thái Runtime ========================
        private EnemyHealth health;
        private Animator animator;
        private Rigidbody2D body;
        private SpriteRenderer view;
        private EnemyController movement;

        private Transform player;
        private PlayerHealth playerHealth;

        private float nextCone;
        private float nextHeal;
        private float nextThrow;
        private bool busy;
        private bool healedThisLife;
        private int basicStreak;
        private int currentState;

        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int WalkState = Animator.StringToHash("Walk");
        private static readonly int ConeState = Animator.StringToHash("Skill1_ConeFire");
        private static readonly int HealState = Animator.StringToHash("Skill2_Heal");
        private static readonly int ThrowState = Animator.StringToHash("Skill3_Throw");

        // ======================== Unity Lifecycle ========================

        // Khởi tạo các component, tắt melee cũ, tìm Player và đăng ký sự kiện mất mạng.
        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            animator = GetComponent<Animator>();
            body = GetComponent<Rigidbody2D>();
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            view = GetComponentInChildren<SpriteRenderer>();
            movement = GetComponent<EnemyController>();

            // NOTE: EnemyMeleeAttack ghi đè animation mỗi frame, làm hỏng animation ra chiêu của boss.
            EnemyMeleeAttack oldMelee = GetComponent<EnemyMeleeAttack>();
            if (oldMelee != null) oldMelee.enabled = false;

            // NOTE: Tìm Player qua component vì Player đang Untagged; FindGameObjectWithTag sẽ trả về null.
            playerHealth = FindFirstObjectByType<PlayerHealth>();
            if (playerHealth != null) player = playerHealth.transform;

            // NOTE: Dừng ở coneLength * 0.8f (không dùng throwRange) để boss vẫn áp sát khạc lửa được.
            if (movement != null) movement.SetStopDistance(coneLength * 0.8f);
            health.LifeLost += OnLifeLost;
        }

        // Chốt lại khoảng cách dừng sau khi toàn bộ Awake của các script khác đã chạy xong.
        private void Start()
        {
            // NOTE: EnemyMeleeAttack.Awake vẫn có thể chạy sau Awake của boss dù bị tắt, nên cần gán lại ở Start.
            if (movement != null) movement.SetStopDistance(coneLength * 0.8f);
        }

        // Huỷ đăng ký sự kiện LifeLost khi boss bị huỷ.
        private void OnDestroy()
        {
            if (health != null) health.LifeLost -= OnLifeLost;
        }

        // ======================== Logic chọn chiêu & di chuyển ========================

        // Reset toàn bộ cooldown và quyền hồi máu khi boss bước sang mạng mới.
        private void OnLifeLost(int livesLeft)
        {
            nextCone = nextHeal = nextThrow = 0f;
            // Mỗi mạng chỉ được hồi máu một lần.
            healedThisLife = false;
            basicStreak = 0;
        }

        // Quay mặt theo Player và chọn chiêu theo độ ưu tiên: Hồi máu -> Phun lửa / Ném cầu lửa -> Walk/Idle.
        private void Update()
        {
            if (player == null || health == null || health.CurrentHealth <= 0) return;

            if (view != null) view.flipX = player.position.x < transform.position.x;

            if (busy) return;

            float distance = Vector2.Distance(transform.position, player.position);

            // stopDistance đặt = coneLength*0.8, nên Yeti/Golem chỉ dừng khi đã vào
            // tầm khạc. Ngoài khoảng đó mà phát Idle thì EnemyController vẫn đẩy tới
            // -> nhân vật trượt. Vì vậy: còn phải đi thì Walk, dừng hẳn mới Idle.
            float stopAt = coneLength * 0.8f;
            bool stillWalking = distance > stopAt;

            // Hồi máu ưu tiên cao nhất khi máu thấp.
            if (!healedThisLife && Time.time >= nextHeal &&
                health.CurrentHealth <= health.MaxHealth * healThreshold)
            {
                StartCoroutine(Heal());
                return;
            }

            // Đòn thường là khạc lửa. Nó chỉ với tới coneLength nên khi Player ở xa
            // vẫn phải giữ được vai trò chủ lực: dùng 2 lượt liền (Golem tự lao vào
            // nhờ di chuyển) rồi mới nhường 1 lượt cho cầu lửa đã hồi.
            bool coneReady = distance <= coneLength && Time.time >= nextCone;
            bool throwReady = distance <= throwRange && Time.time >= nextThrow;

            if (basicStreak >= 2 && throwReady)
            {
                basicStreak = 0;
                StartCoroutine(ThrowFireball());
                return;
            }

            if (coneReady)
            {
                basicStreak++;
                StartCoroutine(ConeFire());
                return;
            }

            // Không khạc được (Player ngoài tầm): ném cầu lửa để giữ áp lực.
            if (throwReady)
            {
                basicStreak = 0;
                StartCoroutine(ThrowFireball());
                return;
            }

            // Chưa tới nơi thì phải phát Walk cho khớp chuyển động.
            Play(stillWalking ? WalkState : IdleState);
        }

        // ======================== Thực thi 3 chiêu thức ========================

        // Chiêu 1: Dừng di chuyển, phun luồng lửa hình nón về phía Player và gây sát thương nếu trúng vùng nón.
        private IEnumerator ConeFire()
        {
            busy = true;
            nextCone = Time.time + coneCooldown;
            SetMovement(false);
            Play(ConeState);

            // NOTE: Bật tia lửa ngay khi bắt đầu animation để tránh cảm giác khạc chậm hơn động tác.
            Vector2 toPlayer = player != null
                ? (Vector2)player.position - (Vector2)transform.position
                : (Vector2)transform.right;

            // NOTE: Chia coneLength cho chiều rộng gốc của sprite nón (2.34 unit) để scale khớp tầm đánh.
            const float ConeSpriteWidth = 2.34f;
            float coneScale = coneLength / ConeSpriteWidth;
            FireConeVfx fire = ShowConeVfx(toPlayer, coneScale);

            yield return new WaitForSeconds(0.6f);

            if (player == null) { SetMovement(true); busy = false; currentState = 0; yield break; }

            // Kiểm ngay trên luồng lửa đã vẽ, không dùng bán kính quanh Golem.
            if (playerHealth != null && fire != null && fire.ContainsPoint(player.position))
            {
                playerHealth.TakeCombatDamage(coneDamage, transform.position);
            }

            yield return new WaitForSeconds(0.4f);
            SetMovement(true);
            busy = false;
            currentState = 0;
        }

        // Chiêu 2: Đứng yên hồi phần trăm máu tối đa (mỗi mạng chỉ dùng tối đa 1 lần).
        private IEnumerator Heal()
        {
            busy = true;
            healedThisLife = true;
            nextHeal = Time.time + healCooldown;
            SetMovement(false);
            Play(HealState);
            ShowVfxAt(transform.position, healVfx, 1f);

            yield return new WaitForSeconds(0.8f);

            int amount = Mathf.RoundToInt(health.MaxHealth * healAmount);
            health.HealBy(amount);

            yield return new WaitForSeconds(0.4f);
            SetMovement(true);
            busy = false;
            currentState = 0;
        }

        // Chiêu 3: Đứng yên, giơ tay ném cầu lửa lớn về vị trí Player hiện tại.
        private IEnumerator ThrowFireball()
        {
            busy = true;
            nextThrow = Time.time + throwCooldown;
            SetMovement(false);
            Play(ThrowState);

            yield return new WaitForSeconds(0.5f);

            if (player != null)
            {
                float facing = view != null && view.flipX ? -1f : 1f;
                Vector3 hand = transform.TransformPoint(new Vector3(
                    throwHandOffset.x * facing, throwHandOffset.y, 0f));
                ShowVfxAt(hand, fireballVfx, 0.6f);

                var go = new GameObject("GolemFireball");
                go.transform.SetParent(transform.parent, true);
                go.transform.position = hand;

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = fireballVfx;
                sr.sortingOrder = 20;

                var ball = go.AddComponent<GolemFireball>();
                ball.Launch(player.position, smallBallSprite, lavaPoolSprite);
            }

            yield return new WaitForSeconds(0.5f);
            SetMovement(true);
            busy = false;
            currentState = 0;
        }

        // ======================== Helpers Animation & VFX ========================

        // Bật hoặc tắt script EnemyController khi boss đang gồng chiêu.
        private void SetMovement(bool on)
        {
            if (movement != null) movement.enabled = on;
        }

        // Phát animation state mới nếu chưa đang phát state đó để tránh reset frame liên tục.
        private void Play(int state)
        {
            if (currentState == state) return;
            currentState = state;
            if (animator != null) animator.Play(state, 0, 0f);
        }

        // Hiện hiệu ứng BurstVfx tại điểm worldPosition (không làm con của Golem).
        // NOTE: Không parent vào Golem vì Golem đang scale 2, sẽ làm nhân đôi kích thước và lệch toạ độ con.
        private void ShowVfxAt(Vector3 worldPosition, Sprite sprite, float scale,
                               Vector2 aimDirection = default)
        {
            if (sprite == null) return;

            var go = new GameObject("VFX_" + sprite.name);
            go.transform.SetParent(transform.parent, true);
            go.transform.position = worldPosition;
            go.transform.localScale = Vector3.one * scale;

            if (aimDirection.sqrMagnitude > 0.0001f)
            {
                float angle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
                go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }

            // Nở ra + mờ dần thay vì bật/tắt tĩnh.
            go.AddComponent<BurstVfx>().Setup(sprite, vfxDuration, growTo: 1.3f);
        }

        // Sinh hiệu ứng luồng lửa hình nón đặt gốc tại miệng Golem và xoay hướng về Player.
        // NOTE: mouthOffset là toạ độ local trước khi scale nên phải nhân lossyScale để khớp miệng thật.
        private FireConeVfx ShowConeVfx(Vector2 toPlayer, float scale)
        {
            if (coneVfx == null) return null;

            Vector2 dir = toPlayer.sqrMagnitude > 0.0001f
                ? toPlayer.normalized
                : (Vector2)transform.right;

            // Miệng trong world. localScale của Golem là 2 nên mouthOffset (local)
            // phải nhân lên, nếu không tia nằm thấp hơn miệng thật.
            float golemScale = Mathf.Abs(transform.lossyScale.x);
            if (golemScale < 0.0001f) golemScale = 1f;

            Vector3 mouth = transform.position
                            + (Vector3)(dir * (mouthOffset.x * golemScale))
                            + Vector3.up * (mouthOffset.y * golemScale);

            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            // Lưới lửa tự đặt mép trái giữa ở miệng, không phụ thuộc pivot import.
            var vfx = new GameObject("VFX_Cone");
            vfx.transform.SetParent(transform.parent, true);
            var fire = vfx.AddComponent<FireConeVfx>();
            fire.Setup(coneVfx, vfxDuration, mouth,
                Quaternion.Euler(0f, 0f, angle), scale);
            return fire;
        }

        // Tính vị trí miệng trong world space dựa trên hướng quay mặt và mouthOffset.
        // NOTE: Sprite Golem có pivot ở chân (y=0) nên Y là chiều cao từ mặt đất lên miệng.
        private Vector3 MouthPosition(Vector2 toPlayer)
        {
            Vector2 facing = toPlayer.sqrMagnitude > 0.0001f
                ? toPlayer.normalized
                : (Vector2)transform.right;

            return transform.position
                   + (Vector3)(facing * mouthOffset.x)
                   + Vector3.up * mouthOffset.y;
        }
    }
}
