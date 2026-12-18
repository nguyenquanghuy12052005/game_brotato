using UnityEngine;

// Kỹ năng khởi đầu (phím Q) của Pháp sư.
public enum MageStarterSkill { Heal, Shockwave, Gravity }
// Bốn nhánh nguyên tố chính của Pháp sư.
public enum MageElement { Fire, Ice, Light, Dark }
// Chiêu cuối (phím E/R tùy scene) của Pháp sư.
public enum MageUltimateKind { TimeStop, StarFall, ArcaneOrb }

// Stores the Mage branch, skill, upgrade and core choices for progression and preview.
// Gắn lên object Player Pháp sư để lưu toàn bộ lựa chọn kỹ năng, bậc nâng cấp và lõi nguyên tố đang kích hoạt.
public sealed class MageLoadout : MonoBehaviour
{
    // ======================== Cấu hình Inspector ========================

    [Header("Choose for Play Mode")]
    [Tooltip("Kỹ năng khởi đầu đang chọn (Hồi phục, Sóng xung kích hoặc Vùng trọng lực).")]
    [SerializeField] private MageStarterSkill starterSkill = MageStarterSkill.Heal;
    [Tooltip("Nhánh nguyên tố chính đang sử dụng (Hỏa, Băng, Quang hoặc Ám).")]
    [SerializeField] private MageElement element = MageElement.Fire;
    [Tooltip("Chiêu cuối đang chọn cho Pháp sư.")]
    [SerializeField] private MageUltimateKind ultimate = MageUltimateKind.TimeStop;

    [Header("Fire, levels 10-12")]
    [Tooltip("Bậc Sức nổ: tăng sát thương nổ của cầu lửa.")]
    [SerializeField, Range(0, 3)] private int blastPower;
    [Tooltip("Bậc Sức cháy: tăng sát thương thiêu đốt theo thời gian.")]
    [SerializeField, Range(0, 3)] private int burnPower;
    [Tooltip("Bậc Tầm nổ: tăng bán kính vụ nổ cầu lửa.")]
    [SerializeField, Range(0, 3)] private int blastRadius;
    [Header("Fire cores")]
    [Tooltip("Lõi Cháy lâu: kéo dài thời gian thiêu đốt lên 5 giây.")]
    [SerializeField] private bool longBurn;
    [Tooltip("Lõi Thêm cầu lửa: mỗi loạt thứ ba bắn thêm hai cầu lửa.")]
    [SerializeField] private bool extraFireballs;
    [Tooltip("Lõi Tập trung đốt: tăng sát thương lên quái đang bị thiêu đốt.")]
    [SerializeField] private bool focusBurning;
    [Tooltip("Lõi Nổ khi chết: quái đang cháy phát nổ khi bị hạ.")]
    [SerializeField] private bool deathExplosion;

    [Header("Ice, levels 10-12")]
    [Tooltip("Bậc Làm chậm: tăng phần trăm làm chậm quái trúng băng.")]
    [SerializeField, Range(0, 3)] private int strongerSlow;
    [Tooltip("Bậc Đóng băng: tăng thời gian đóng băng mục tiêu.")]
    [SerializeField, Range(0, 3)] private int longerFreeze;
    [Tooltip("Bậc Sát thương lạnh: tăng sát thương gây lên quái đang bị lạnh.")]
    [SerializeField, Range(0, 3)] private int chilledDamage;
    [Header("Ice cores")]
    [Tooltip("Lõi Lạnh sâu: tăng mạnh hiệu quả làm chậm lên 45%.")]
    [SerializeField] private bool deepCold;
    [Tooltip("Lõi Tụ Hàn: tích tụ tối đa hai tầng sát thương lạnh.")]
    [SerializeField] private bool coldFocus;
    [Tooltip("Lõi Giòn vỡ: tăng sát thương lên quái đang bị đóng băng.")]
    [SerializeField] private bool brittle;
    [Tooltip("Lõi Lan băng: băng lan dấu lạnh sang quái đứng gần.")]
    [SerializeField] private bool spreadCold;

    [Header("Light, levels 10-12")]
    [Tooltip("Bậc Thêm nhịp: tăng số nhịp đánh của cột sáng.")]
    [SerializeField, Range(0, 3)] private int extraPulses;
    [Tooltip("Bậc Tầm cột sáng: tăng bán kính vùng tác dụng của cột sáng.")]
    [SerializeField, Range(0, 3)] private int pillarRadius;
    [Tooltip("Bậc Sức nhịp: tăng sát thương mỗi nhịp của cột sáng.")]
    [SerializeField, Range(0, 3)] private int pulsePower;
    [Header("Light cores")]
    [Tooltip("Lõi Dư quang: thêm một nhịp sát thương sau khi cột sáng kết thúc.")]
    [SerializeField] private bool afterglow;
    [Tooltip("Lõi Phán Quyết: mỗi ba nhịp gây thêm sát thương phán quyết.")]
    [SerializeField] private bool judgement;
    [Tooltip("Lõi Dẫn sáng: cột sáng giúp tăng tốc độ di chuyển cho Pháp sư.")]
    [SerializeField] private bool guideLight;
    [Tooltip("Lõi Chói mắt: làm giảm sát thương của quái trúng cột sáng.")]
    [SerializeField] private bool dazzle;

    [Header("Dark, levels 10-12")]
    [Tooltip("Bậc Số mục tiêu: tăng số mục tiêu tối đa chịu lời nguyền.")]
    [SerializeField, Range(0, 3)] private int extraCurseTargets;
    [Tooltip("Bậc Sức nguyền: tăng sát thương lời nguyền gây ra.")]
    [SerializeField, Range(0, 3)] private int cursePower;
    [Tooltip("Bậc Suy yếu: tăng mức giảm sức mạnh của quái bị nguyền.")]
    [SerializeField, Range(0, 3)] private int curseWeakness;
    [Header("Dark cores")]
    [Tooltip("Lõi Đa ấn: nâng giới hạn nguyền lên năm mục tiêu.")]
    [SerializeField] private bool manySeals;
    [Tooltip("Lõi Dày Vò: mỗi ba lần trúng gây thêm sát thương dồn.")]
    [SerializeField] private bool torment;
    [Tooltip("Lõi Suy nhược: tăng hiệu quả làm chậm và giảm sát thương của quái.")]
    [SerializeField] private bool frailty;
    [Tooltip("Lõi Di chúc: chuyển lời nguyền sang quái gần khi mục tiêu chết.")]
    [SerializeField] private bool testament;

    // ======================== Thuộc tính đọc trạng thái ========================

    public MageStarterSkill StarterSkill => starterSkill;
    public MageElement Element => element;
    public MageUltimateKind Ultimate => ultimate;
    public int BlastPower => blastPower;
    public int BurnPower => burnPower;
    public int BlastRadius => blastRadius;
    public bool LongBurn => longBurn;
    public bool ExtraFireballs => extraFireballs;
    public bool FocusBurning => focusBurning;
    public bool DeathExplosion => deathExplosion;
    public int StrongerSlow => strongerSlow;
    public int LongerFreeze => longerFreeze;
    public int ChilledDamage => chilledDamage;
    public bool DeepCold => deepCold;
    public bool ColdFocus => coldFocus;
    public bool Brittle => brittle;
    public bool SpreadCold => spreadCold;
    public int ExtraPulses => extraPulses;
    public int PillarRadius => pillarRadius;
    public int PulsePower => pulsePower;
    public bool Afterglow => afterglow;
    public bool Judgement => judgement;
    public bool GuideLight => guideLight;
    public bool Dazzle => dazzle;
    public int ExtraCurseTargets => extraCurseTargets;
    public int CursePower => cursePower;
    public int CurseWeakness => curseWeakness;
    public bool ManySeals => manySeals;
    public bool Torment => torment;
    public bool Frailty => frailty;
    public bool Testament => testament;

    // ======================== API cập nhật & tra cứu Loadout ========================

    public void SelectStarter(MageStarterSkill value) { starterSkill = value; }
    public void SelectElement(MageElement value) { element = value; }
    public void SelectUltimate(MageUltimateKind value) { ultimate = value; }

    // Lấy bậc nâng cấp hiện tại (chỉ số 0..2) tương ứng với nguyên tố đang chọn.
    public int GetTier(int index)
    {
        switch (element)
        {
            case MageElement.Fire: return index == 0 ? blastPower : index == 1 ? burnPower : blastRadius;
            case MageElement.Ice: return index == 0 ? strongerSlow : index == 1 ? longerFreeze : chilledDamage;
            case MageElement.Light: return index == 0 ? extraPulses : index == 1 ? pillarRadius : pulsePower;
            default: return index == 0 ? extraCurseTargets : index == 1 ? cursePower : curseWeakness;
        }
    }

    // Đặt bậc nâng cấp theo giới hạn 0..3 của chế độ thử nghiệm Magical.
    public void SetTier(int index, int value) => SetTierRank(index, Mathf.Clamp(value, 0, 3));

    // Đặt bậc nâng cấp theo trần tối đa của chế độ tích hợp (MaxBranchUpgradeRank).
    internal void SetIntegratedTier(int index, int value) =>
        SetTierRank(index, Mathf.Clamp(value, 0, GameplayProgressionRules.MaxBranchUpgradeRank));

    // Ghi giá trị bậc nâng cấp vào đúng trường dữ liệu của nguyên tố đang hoạt động.
    private void SetTierRank(int index, int value)
    {
        switch (element)
        {
            case MageElement.Fire:
                if (index == 0) blastPower = value;
                else if (index == 1) burnPower = value;
                else blastRadius = value;
                break;
            case MageElement.Ice:
                if (index == 0) strongerSlow = value;
                else if (index == 1) longerFreeze = value;
                else chilledDamage = value;
                break;
            case MageElement.Light:
                if (index == 0) extraPulses = value;
                else if (index == 1) pillarRadius = value;
                else pulsePower = value;
                break;
            case MageElement.Dark:
                if (index == 0) extraCurseTargets = value;
                else if (index == 1) cursePower = value;
                else curseWeakness = value;
                break;
        }
    }

    // Kiểm tra lõi thứ index (0..3) của nguyên tố hiện tại đã mở khóa hay chưa.
    public bool GetCore(int index)
    {
        switch (element)
        {
            case MageElement.Fire: return index == 0 ? longBurn : index == 1 ? extraFireballs : index == 2 ? focusBurning : deathExplosion;
            case MageElement.Ice: return index == 0 ? deepCold : index == 1 ? coldFocus : index == 2 ? brittle : spreadCold;
            case MageElement.Light: return index == 0 ? afterglow : index == 1 ? judgement : index == 2 ? guideLight : dazzle;
            default: return index == 0 ? manySeals : index == 1 ? torment : index == 2 ? frailty : testament;
        }
    }

    // Bật hoặc tắt lõi thứ index (0..3) cho nguyên tố hiện tại.
    public void SetCore(int index, bool value)
    {
        switch (element)
        {
            case MageElement.Fire:
                if (index == 0) longBurn = value;
                else if (index == 1) extraFireballs = value;
                else if (index == 2) focusBurning = value;
                else deathExplosion = value;
                break;
            case MageElement.Ice:
                if (index == 0) deepCold = value;
                else if (index == 1) coldFocus = value;
                else if (index == 2) brittle = value;
                else spreadCold = value;
                break;
            case MageElement.Light:
                if (index == 0) afterglow = value;
                else if (index == 1) judgement = value;
                else if (index == 2) guideLight = value;
                else dazzle = value;
                break;
            case MageElement.Dark:
                if (index == 0) manySeals = value;
                else if (index == 1) torment = value;
                else if (index == 2) frailty = value;
                else testament = value;
                break;
        }
    }
}
