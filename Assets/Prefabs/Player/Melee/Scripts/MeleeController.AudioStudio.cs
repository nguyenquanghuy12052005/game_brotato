using System;
using UnityEngine;

// Phần mở rộng của MeleeController phục vụ AudioPreviewScene để tua và phát thử kỹ năng/bị động theo mốc thời gian.
public sealed partial class MeleeController
{
    // Used only by AudioPreviewScene. The existing sandbox keeps its own time and GUI.
    internal bool AudioStudio { get; set; }
    internal bool StudioReady => actor != null;
    internal float StudioDuration => selection == Preview.Basic && skillIndex != 0 ? AttackDuration : CurrentSkillDuration;

    // Chuẩn bị form, kỹ năng, bia mục tiêu và trạng thái VFX cho phiên nghe thử trong AudioPreviewScene
    internal void StudioPrepare(int form, int skill, bool targets, bool effects)
    {
        hear = hitStop = shake = false;
        previewV2 = skill != 0;
        polishedPreview = true;
        SetFreeMode(false);
        SelectForm(form);
        branch = Mathf.Max(1, form);
        aim = locomotionDirection = 2;
        selection = skill < 0 ? Preview.Basic : Preview.Q1;
        skillIndex = Mathf.Max(0, skill);
        if (skill < 0) skillIndex = 1;
        skillGroup = Array.FindIndex(V2Slots, slots => Array.IndexOf(slots, skillIndex) >= 0);
        previewLoadout[0] = -1;
        targetCount = targets ? 3 : 0;
        showEffects = effects;
        ResetPractice();
        ConfigureEffect();
        RestartPlayback();
        paused = true;
        if (skill == 0) dummy.enabled = targets;
    }

    // Quy đổi một beat (và tỷ lệ nội suy trong beat) sang thời gian giây thực tế của kỹ năng đang chọn
    internal float StudioTimeOf(int beat, float fraction = 0)
    {
        int index = Mathf.Clamp(beat, 0, Chosen.Beats.Length - 1);
        return Mathf.Lerp(Chosen.Starts[index], Chosen.Starts[index + 1], fraction);
    }

    // Lấy mẫu khung hình tại mốc time; hỗ trợ giữ nguyên tư thế nhân vật khi chỉ muốn xem VFX/bia
    internal void StudioSample(float time, float delta, bool effects, bool targets, bool freezeActor)
    {
        Sprite previous = actor.sprite;
        Vector3 previousPosition = actor.transform.position;
        Color previousColor = actor.color;
        showEffects = effects;
        practiceTime += Mathf.Max(0, delta);
        clock = time;
        Render();
        if (!targets)
        {
            dummy.enabled = false;
            foreach (var target in trainingTargets)
                if (target != null) target.Renderer.enabled = false;
        }
        // NOTE: Lưu lại sprite, vị trí và màu trước khi Render để khôi phục nếu freezeActor bật (tránh nhân vật di chuyển khi chỉ nghe thử hiệu ứng).
        if (!freezeActor) return;
        actor.sprite = previous;
        actor.transform.position = previousPosition;
        actor.color = previousColor;
        actor.enabled = true;
    }

    // Thiết lập kịch bản nghe thử bị động (Passive) với bia mục tiêu đặt sẵn trước mặt nhân vật
    internal void StudioPassive(int choice, bool targets, bool effects)
    {
        StudioPrepare(0, -1, targets, effects);
        previewLoadout[0] = choice;
        if (targets && trainingTargets[0] != null)
            trainingTargets[0].Renderer.transform.position = FreeSpawn + TrainingFloor + DummyLift + AimVector * 1.45f;
    }

    // Kích hoạt ngay hiệu ứng và âm thanh của bị động đang chọn trong studio
    internal void StudioFirePassive()
    {
        TriggerPassive(ActorPosition, AimVector);
    }
}
