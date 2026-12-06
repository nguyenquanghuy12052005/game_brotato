# Nghiên cứu VFX Yeti — rõ chiêu, ít thành phần

Ngày: 2026-12-06. Phạm vi: Unity 6000.3.22f1 / URP 2D; **chỉ nghiên cứu, không sửa code/asset/package**. Repo đang lưu hướng dẫn và quyết định dạng Markdown trong `docs/`, nên ghi chú này theo cùng quy ước. Các số chỉnh hình bên dưới là **đề xuất để thử**, không phải chuẩn Unity hay kết quả Play Mode.

## 1. Kết luận tối thiểu (đề xuất áp dụng)

| Chiêu / luật cần giữ | Thay đổi hình ảnh nhỏ nhất nên làm |
|---|---|
| **Tuyết: đúng một quả cầu đặc, bay thẳng** | Một hình tròn kín, thân trắng ngà + bóng xanh ở một phía + một điểm sáng; bỏ mọi cục tuyết vệ tinh, kể cả chi tiết đã vẽ trong PNG. Giữ hướng lúc phóng, không bám mục tiêu. Chuyển động bay + xoay nhẹ phần hình đã đủ; không cần thêm orbit/halo. Nếu vẫn khó đọc hướng, chỉ thử một vệt rất ngắn sau đuôi, không thêm nhiều hạt. |
| **Bẫy: tâm cố định, báo 1 giây → giam 2 giây nếu còn trong vùng** | Chốt tâm tại vị trí Player lúc tạo vòng. **Viền ngoài luôn giữ đúng bán kính trúng**; cho một vòng phụ bên trong tiến tới viền để đếm 1 giây, không co cả vùng nguy hiểm. Khi kích hoạt: gai băng mọc nhanh từ đất, thân lồng giữ hình chắc trong 2 giây; cuối cùng nứt/vỡ ngắn. Dùng vài sprite/phần hình dịch chuyển hoặc scale, không chỉ một ảnh mờ đứng im. Không hiện lồng nếu né thành công. |
| **Bão: toàn map, slow 50% trong 3 giây** | Hai lớp tuyết trôi chéo cùng chiều: nhỏ/chậm phía sau, lớn/nhanh thưa phía trước; một lớp sương rất nhẹ chỉ làm nền, **không phải hiệu ứng chính**. Giữ Player, đạn và viền bẫy đọc được. Dấu trạng thái `-50% · 3s`/biểu tượng tại Player giúp phân biệt slow với đóng băng. Phủ đúng biên map, không dùng khoảng cách tới boss. |

**Ưu tiên:** sửa sai lệch viền bẫy → sửa silhouette quả cầu → làm lồng băng có pha dựng/vỡ → giảm nhiễu bão. Không cần Asset Store, VFX Graph, package, bloom hay shader mới cho bản đầu.

## 2. Điều nguồn chính thức thực sự nói

- **[R1] Riot — Clarity in League:** gameplay phải truyền đạt rõ để nhận biết/phản ứng; hiệu ứng quan trọng/CC cần nổi bật theo thứ bậc; hạn chế nhiễu hình. Bài viết cũng nêu hitbox không khớp hiệu ứng là vấn đề clarity. **Suy luận cho dự án:** viền bẫy phải khớp vùng kiểm trúng; bão không được che chiêu nguy hiểm khác. Riot không quy định vòng 1 giây, lồng 2 giây hay palette cụ thể cho Yeti. [Nguồn](https://www.leagueoflegends.com/en-us/news/dev/clarity-in-league/)
- **[U1] Unity 6.0 — Main module:** `Simulation Space` có Local/World/Custom; Local đi cùng parent, World mô phỏng trong không gian thế giới; `Start Lifetime` là tuổi thọ hạt, `Max Particles` giới hạn số hạt đồng thời. **Suy luận:** nếu sau này thay nhiều object tuyết bằng Particle System có sẵn, chọn World cho bão cố định theo map và đặt giới hạn hạt; không phát minh hệ thống riêng. [Nguồn](https://docs.unity.com/en-us/engine/6000.0/manual/visual-effects/particle-systems/particle-system-modules/part-sys-main-module)
- **[U2] Unity 6.0 — Shape module:** có vùng phát `Box` và `Rectangle`, điều chỉnh vị trí/xoay/scale vùng phát. **Suy luận:** có thể dùng một vùng phát chữ nhật theo biên map cho tuyết thay vì hạt quay quanh boss/Player. Đây là lựa chọn dự phòng, không yêu cầu viết lại hiệu ứng đang có. [Nguồn](https://docs.unity.com/en-us/engine/6000.0/manual/visual-effects/particle-systems/particle-system-modules/part-sys-shape-module)
- **[U3] Unity 6.0 — Trail Renderer:** `Time` là tuổi thọ mỗi điểm vệt tính bằng giây; `Min Vertex Distance` là khoảng cách tối thiểu giữa các điểm theo world units. **Suy luận:** nếu thật sự cần chỉ hướng tuyết, thử vệt 0,05–0,10 giây, bề rộng nhỏ hơn thân; bỏ nếu làm người chơi thấy thành nhiều quả hoặc che hình. Các số này là đề xuất, không phải Unity khuyến nghị. [Nguồn](https://docs.unity.com/en-us/engine/6000.0/manual/visual-effects/lines-trails-billboards/rendering-trails/class-trail-renderer)
- **[U4] Unity 6.0 — 2D lighting in URP:** tài liệu mô tả hệ 2D Light và shader graph tương thích ánh sáng 2D. **Giới hạn:** đây không phải bằng chứng mọi material hạt/trail dựng sẵn đều hiển thị đúng trong Renderer 2D; cần thử material và sorting trên renderer thực tế. Không chọn shader chỉ vì tên chứa “Particles”. [Nguồn](https://docs.unity.com/en-us/engine/6000.0/manual/unity2d/2d-urp/2d-index)

## 3. Đối chiếu repo tại thời điểm nghiên cứu

- Prefab đã lưu `freezeWarning=1`, `freezeDuration=2`, `slowMultiplier=0.5`, `slowDuration=3`; hình bão lại là **3,5 giây**. Đề xuất đồng bộ phần bão mạnh với đúng 3 giây slow; nếu giữ đuôi tan 0,5 giây, phải cho thấy đó chỉ là dư âm, không còn trạng thái. [YetiBoss.prefab:252–258](../Assets/Prefabs/Enemy/Boss/Yeti/YetiBoss.prefab#L252-L258)
- Cảnh báo hiện giảm scale xuống **75%** trong khi kiểm khoảng cách vẫn dùng `radius` ban đầu: hình dễ báo an toàn giả ở viền. Tâm đang được đặt một lần trong `Setup`; giữ hành vi này. [YetiFreezeZone:23–35](../Assets/Scripts/Enemy/YetiFreezeZone.cs#L23-L35), [cảnh báo và kiểm trúng:42–64](../Assets/Scripts/Enemy/YetiFreezeZone.cs#L42-L64)
- Lồng hiện chỉ là một SpriteRenderer, alpha 0,9 và bị huỷ sau thời gian freeze; chưa có pha mọc/nứt. [YetiFreezeZone:77–95](../Assets/Scripts/Enemy/YetiFreezeZone.cs#L77-L95)
- Tuyết đã chốt hướng một lần rồi tịnh tiến theo hướng đó; không cần đổi đường bay để cải thiện VFX. Phần hình hiện chỉ một SpriteRenderer, nhưng comment xác nhận PNG có các cục tuyết nhỏ/tinh thể ở viền: **một renderer không đồng nghĩa một quả cầu liền khối nhìn thấy**. [YetiSnowball:26–35](../Assets/Scripts/Enemy/YetiSnowball.cs#L26-L35), [chuyển động:45–59](../Assets/Scripts/Enemy/YetiSnowball.cs#L45-L59), [SnowballVfx:3–10](../Assets/Scripts/Enemy/SnowballVfx.cs#L3-L10)
- Bão hiện có ba lớp tổng **830** hạt dạng GameObject/SpriteRenderer và sương alpha 0,28; đã có dịch chuyển chéo, không cần thêm hệ orbit. Giảm lớp/mật độ trước; chỉ chuyển sang 1–2 Particle System built-in nếu Profiler cho thấy cần thiết. Không khẳng định 830 object chắc chắn gây lag khi chưa đo. [YetiBlizzard:15–21](../Assets/Scripts/Enemy/YetiBlizzard.cs#L15-L21), [tạo lớp:46–49](../Assets/Scripts/Enemy/YetiBlizzard.cs#L46-L49), [tạo object:98–105](../Assets/Scripts/Enemy/YetiBlizzard.cs#L98-L105), [dịch chuyển:140–164](../Assets/Scripts/Enemy/YetiBlizzard.cs#L140-L164)
- Vùng bão gọi vào hiện lấy center X của map nhưng hardcode half-width 17, half-height 10. **Needs verification:** khớp biên map thực tế, kể cả khi camera đi tới góc. [YetiBossAI:260–272](../Assets/Scripts/Enemy/YetiBossAI.cs#L260-L272)

## 4. Kiểm tra thủ công tối thiểu và giới hạn

1. Xem quả cầu ở kích thước chơi thật trên nền tuyết: silhouette kín, chỉ một khối; không có cục nhỏ quay hay nhiều điểm sáng giả thành đạn.
2. Bước qua sát viền bẫy trong 1 giây: tâm/viền không đuổi Player; đúng viền đúng kết quả, thoát thì không giam; trúng thì thấy lồng trong đúng 2 giây.
3. Đi bốn góc map khi bão chạy: tuyết có chuyển động, phủ map nhưng còn đọc được Player/đạn/bẫy; slow 50% hết sau 3 giây; pause/game over không để hình và trạng thái lệch nhau.
4. Kiểm sorting/material trong URP 2D và Profiler khi bão + bẫy + đạn cùng xuất hiện. Đo trước khi đổi công nghệ.

**Chưa thực hiện:** Play Mode, kiểm ảnh PNG trực quan, đo FPS/overdraw, kiểm override trong scene/instance, xác minh đầy đủ biên map. Đối chiếu code/prefab chỉ là kiểm tĩnh, không phải chứng nhận gameplay.

**Giới hạn nguồn:** đã gọi `web_fetch` các nguồn chính thức trên; URL Unity cũ chuyển sang cổng mới. Canonical Unity trả HTTP 200 nhưng bộ trích xuất chỉ trả tiêu đề, nên kiểm thêm HTML chính thức bằng Python `urllib` để đọc các thuộc tính nêu trên. Dùng tài liệu **Unity 6.0**, không giả là đã kiểm chứng riêng bản 6000.3.22f1. Riot là kinh nghiệm first-party của một game khác, không phải benchmark cho game này. Không lấy các trang 404/chuyển hướng thất bại làm bằng chứng.
