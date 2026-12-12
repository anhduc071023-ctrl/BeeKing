# 🐝 Vương Quốc Mùa Hoa — BeeKing 3D

**Chiến thuật xây tổ ong 3D kết hợp chỉ huy quân đoàn, tiến hóa đột biến và thủ thành Roguelike**, phát triển trên **Unity `6000.0.54f1` (URP `17.0.4`)**, tối ưu cho màn hình ngang **Mobile-First Landscape (`1920×1080`)**.

> **Cốt truyện:** Thuở ban sơ, Vương Quốc Mùa Hoa là khu rừng rực rỡ bên dòng suối trong lành. Nguồn nước ô nhiễm tràn về khiến côn trùng rừng già đột biến mất kiểm soát, tàn phá khu rừng và làm Cây Cổ Thụ héo úa. Từ mầm non cuối cùng còn giữ được phấn hoa tinh khiết, Nữ Hoàng Mật Vàng thức tỉnh dẫn dắt quân đoàn ong xây tổ, tiến hóa và giải cứu khu rừng.

---

## ✨ Điểm Nổi Bật

- **Xây dựng — Đế chế trong tổ:**
  - Thiết kế tổ lục giác **1 tầng tinh gọn (tối đa 19 ô sáp)** tập trung vào chiều sâu nâng cấp (`Buồng Chúa C1–C3`, `Kho Lương`, `Xưởng Sáp`, `Buồng Ấu Trùng`, `Ô Ở Đàn Ong`, `Buồng Trị Thương`, `Viện Chuyển Dạng`, `Viện Quân Sự`, `Buồng Chúa Non`).
  - Tự do hoán đổi vị trí buồng miễn phí, phân bổ loài ong từng ô ở, kích hoạt **Sữa Chúa 2× tốc ấp**, và cấu hình số Ong Thợ tự động thu hoạch Mật/Phấn trực tiếp trong **Kho Lương**.
- **Chỉ huy — Quân đoàn ong chiến thuật:**
  - Quân đội bay theo **đường ngắn nhất thời gian thực** trên bản đồ thung lũng 360° (không dịch chuyển tức thời), đòi hỏi tính toán thời gian di chuyển giữa công thành và thủ tổ.
  - Kẻ địch chủ động hành quân tập kích tổ để trộm ấu trùng & phá Lõi Tổ — hiển thị trực tiếp **đường đi, mũi tên và thời gian tới (ETA)** trên bản đồ cùng màn hình phụ **PiP thủ tổ trực tiếp** khi đang giao tranh bên ngoài.
- **Tiến hóa — Giống loài mới & Roguelike:**
  - **Viện Chuyển Dạng:** 9 đột biến (chia 2 nhánh *Phát Triển* & *Quân Sự*), mở khóa các chủng quân tinh nhuệ: **Ong Thiết Giáp**, **Ong Sát Thủ Gió**, và **Ong Pháp Sư Phấn** (ném bom phấn hồi `5 HP / 2.5s` + buff Nhiệt Huyết).
  - **Viện Quân Sự:** 4 nhánh công nghệ toàn quân (Kim Độc, Giáp Chitin, Phản Xạ & Chí Mạng, Dược Phẩm & Bụi Phấn) dùng chung cho cả Tổ Mẹ và Tổ Con.
  - **9 Thẻ Phước Lành Phấn Hoa + 3 Bộ Combo Synergy** (*Độc & Bão Kích*, *Thành Trì Sáp*, *Mùa Hoa Sinh Sôi*).
- **Hệ thống Boss kỹ năng riêng biệt:**
  - **Kiến Chúa Đại Đàn** (gọi quân tiếp viện liên tục), **Nhện Chúa Tơ Độc** (phun nọc độc & giăng lưới tơ trói đàn), **Bọ Ngựa Phong Lan** (ám sát lẻn ra hàng sau), **Chuồn Chuồn Bão Ngọc** (loạn vũ chém xoáy), **Bọ Sừng Thép** (xung phong đẩy lùi & dậm đất gây choáng).
  - **Đại Chúa Vò Vẽ Hoàng Kim (Trùm Cuối C6):** tự tăng sức mạnh theo quy mô quân đoàn của người chơi, sở hữu kỹ năng **Lôi Đình Đế Vương** gây sát thương & làm choáng toàn sân `1.5s`.

---

## 🗺️ Chế Độ Chơi & 6 Chương Chiến Dịch

| Chế độ / Chương | Nội dung chính |
|---|---|
| **Chương 1 · Phấn Hoa Thức Tỉnh** | 13 bước hướng dẫn trọn vẹn (thu hoạch, xây buồng, tuyển quân, trinh sát, tự thu trong kho, săn Boss Phụ, Viện Chuyển Dạng, Viện Quân Sự, nâng Buồng Chúa, đổi chỗ ở & Sữa Chúa 2×) · Trùm: **Kiến Chúa Đại Đàn** |
| **Chương 2 · Đêm Rừng Tơ** | Bản đồ đêm + 5 bước hướng dẫn chi tiết **Tách Đàn Lập Tổ Con** (xây Buồng Chúa Non → ấp Chúa Non → chiếm Hốc Cây → gửi đoàn lập tổ → vận hành & cống nạp) · Trùm: **Nhện Chúa Tơ Độc** |
| **Chương 3 · Đồi Nhãn Nhiễm Độc** | Quái đột biến hồi máu · Trùm: **Bọ Ngựa Phong Lan** |
| **Chương 4 · Hẻm Núi Cuồng Nộ** | Quái cuồng chiến dưới 50% HP · Trùm: **Chuồn Chuồn Bão Ngọc** |
| **Chương 5 · Đêm Bão Vách Giáp Sắt** | Bản đồ đêm + Giáp Chitin · Trùm: **Đại Tướng Bọ Sừng Thép** |
| **Chương 6 · Lõi Cây Cổ Thụ** | Tổng lực giải cứu Cây Cổ Thụ + cảnh kết Cây Cổ Thụ nở hoa 3D & bảng xếp hạng SS–C · Trùm: **Đại Chúa Vò Vẽ Hoàng Kim** |
| **Sinh Tồn Vô Tận** | Thủ Wave không giới hạn, bốc Thẻ Phước Lành ở Turn 1 & mỗi mốc 5 Wave Boss, tách đàn chi viện liên tổ |
| **Thử Thách Hằng Ngày** | Chung seed theo ngày (`yyyyMMdd`) cho toàn bộ bản đồ, biến số Wave & thẻ bốc |
| **Thư Viện 3D** | Xem mô hình 3D xoay trực tiếp cùng chỉ số chi tiết của toàn bộ loài Ong & Boss |

---

## 🛠️ Yêu Cầu & Cách Mở Dự Án

- **Unity Editor:** `6000.0.54f1` (Universal Render Pipeline `17.0.4`)
- **Scene chính:** `Assets/Scenes/BeeKingMain.unity`

### Chạy trong Unity Editor
1. Clone repository:
   ```bash
   git clone https://github.com/anhduc071023-ctrl/BeeKing.git
   ```
2. Mở thư mục dự án bằng **Unity Hub** với phiên bản **Unity `6000.0.54f1`**.
3. Mở scene `Assets/Scenes/BeeKingMain.unity` và bấm **Play** (lần đầu vào game sẽ phát đoạn giới thiệu cốt truyện 30s kèm nhạc nền, các lần sau vào thẳng Menu chính).

### Build Scene & Kiểm Chứng Tự Động
Trong thanh menu Unity Editor, chạy:
- **`Flower Kingdom/9 - Build & Verify BeeKing Game`**: Tự động dựng lại toàn bộ prefab 3D, scene `BeeKingMain.unity`, chạy bộ kiểm thử mô phỏng (`BeeKingChecks`) và xuất ảnh kiểm tra giao diện vào `Temp/UIReview/`.
- **`BeeKing/Mobile/Apply Android Compression Preset (ASTC + Vorbis)`**: Áp dụng cấu hình nén texture ASTC & âm thanh Vorbis tối ưu dung lượng khi build Android APK/AAB.

---

## 📁 Cấu Trúc Thư Mục Chính

```text
Assets/
├── BeeKing/
│   ├── Editor/                 # Bộ builder dựng scene, prefab 3D, icon & kiểm thử tự động (BeeKingChecks)
│   ├── Intro/                  # Ảnh minh họa & nhạc nền cho đoạn giới thiệu cốt truyện 30s trong game
│   ├── Resources/Portraits/    # Chân dung Nữ Hoàng Mật Vàng đồng bộ từ cảnh cuối intro
│   └── Scripts/
│       ├── BeeKingGameController.cs
│       ├── Simulation/         # BeeKingCoreDefs, BeeKingCoreSave, BeeKingCoreSim, CampaignDirector, SwarmCombatEngine
│       ├── Presentation/       # HiveCutawayWorldView, TerritoryValleyWorldView, CombatArenaWorldView, Audio & Juice
│       └── UI/                 # BeeKingHUDController, BeeKingIntroPlayer, BeeKingTheme, SafeAreaFitter
├── FlowerKingdom/              # Tài nguyên 3D môi trường, côn trùng & hoạt ảnh
├── FlowerKingdomAudio/         # Nhạc nền & hiệu ứng âm thanh
└── Scenes/
    └── BeeKingMain.unity       # Scene gameplay hoàn chỉnh
BeeKingGDD/                     # Tài liệu thiết kế game (GDD & Checklist)
GAME_DESIGN_SYNC.md             # Tài liệu đồng bộ thiết kế & kỹ thuật
```
