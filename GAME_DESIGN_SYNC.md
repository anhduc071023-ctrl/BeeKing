# Vương Quốc Mùa Hoa (BeeKing 3D) — Living Game Design Doc

> Đồng bộ 1:1 với mã nguồn Unity 6000.0 (`URP 17.0.4`) · Mục tiêu: **Mobile-First Landscape (`1920×1080`)**, 60 FPS (hỗ trợ 30 FPS tiết kiệm pin), nhẹ gọn để phân phối Android APK / Google Drive.

---

## 1. Core Loop & Pillars
1. **Xây tổ lục giác 2 tầng (`HiveCutawayWorldView`):** Xây buồng trực tiếp trên ô sáp, di chuyển/đổi chỗ buồng miễn phí xuống Tầng 2 (`-30%` sát thương khi tổ bị tập kích).
2. **Thám hiểm sương mù & Chiến đấu 3D (`TerritoryValleyWorldView` + `CombatArenaWorldView`):** Trinh Sát tiêu hao 1 lần soi sáng bản đồ → Thu hoạch Mật/Phấn (chỉ Ong Thợ, không cần hộ tống) → Công thành phá Ổ Địch (bản đồ nở hoa xanh trở lại) → Hạ Trùm Chương.
3. **Roguelike & Tiến hóa (`BeeKingCoreSim`):** Viện Chuyển Dạng (9 đột biến chia 2 mục *Quân Sự* / *Phát Triển*), Viện Quân Sự (4 nhánh công nghệ C1–5), và **9 Thẻ Phước Lành Phấn Hoa + 3 Bộ Combo Synergy**.

---

## 2. Cấu Trúc 6 Chương Chiến Dịch (Khóa Tuần Tự)
| Chương | Tên & Không khí | Bất lợi bản đồ | Cơ chế mở khóa mới | Trùm Cuối |
|---|---|---|---|---|
| **C1** | Phấn Hoa Thức Tỉnh (Ngày) | Không | 8 bước hướng dẫn cơ bản, 2 Nhà Địch, Boss Phụ lấy Dấu, Đột Biến | Kiến Chúa Đại Đàn |
| **C2** | Đêm Rừng Tơ (Đêm) | Bẫy Tơ Nhện | Viện Quân Sự (4 nhánh), Tổ Tầng 2 (`-30%` ST), xây lại Đột Biến với **4 Dấu** & tài nguyên dồi dào | Nhện Chúa Tơ Độc |
| **C3** | Đồi Nhãn Nhiễm Độc (Ngày) | Quái Đột Biến (+15% HP & hồi máu) | **Tách Đàn Lập Tổ Con (`Buồng Chúa Non`)** & hướng dẫn 3 bước | Bọ Ngựa Phong Lan |
| **C4** | Hẻm Núi Cuồng Nộ (Ngày) | Cuồng Chiến (<50% HP +22% tốc đánh) | Phòng thủ đa hướng 360°, chi viện liên tổ | Chuồn Chuồn Bão Ngọc |
| **C5** | Đêm Bão Vách Giáp Sắt (Đêm) | Giáp Chitin (-14% ST thường) | Viện Quân Sự Cấp 2 (Tinh Nhuệ C4–5, hào quang `+6% ATK/HP`) | Đại Tướng Bọ Sừng Thép |
| **C6** | Lõi Cây Cổ Thụ (Ngày) | Đủ 3 hiệu ứng + Huyết chiến | 5 ổ độc + **Cảnh Kết Cây Cổ Thụ Nở Hoa 3D** + Thẻ Xếp Hạng SS/S/A/B/C | Đại Chúa Vò Vẽ Hoàng Kim |

---

## 3. Chế Độ Chơi Lại & Viral
- **Sinh Tồn Vô Tận (`EndlessSurvival`):** Nhận 1 thẻ ngay Turn 1 + thêm thẻ mỗi 5 Wave Boss (tối đa 9 thẻ), Biến Số Wave bất lợi mỗi mốc Boss, tách đàn tối đa 3 tổ & bấm **Chi Viện Liên Tổ**.
- **Thử Thách Hằng Ngày (`StartDailyChallenge`):** Dùng seed cố định theo ngày (`yyyyMMdd`) cho cả bố cục, Biến Số Wave và chuỗi thẻ 1/3 → đảm bảo mọi người chơi cùng ngày có đề bài giống hệt nhau để chụp **Thẻ Xếp Hạng** so kè điểm.

---

## 4. 3 Bộ Combo Thẻ Phước Lành (Kích Hoạt Từ 2/3 Thẻ)
| Bộ Combo | Các thẻ thuộc bộ | Hiệu ứng kích hoạt (2+ thẻ) |
|---|---|---|
| **Bộ Độc & Bão Kích** | Nọc Độc Dây Chuyền · Độc Châm Song Tiễn · Sát Thủ Liên Hoàn | `+2` ST Chảy Máu/Độc & `+6%` Chí Mạng toàn quân |
| **Bộ Thành Trì Sáp** | Phấn Hoa Giáp Sáp · Giáp Gai Phản Đòn · Lõi Tổ Kim Cương | Toàn quân `-12%` ST nhận vào & Lõi Tổ hồi `+2 HP / 6s` |
| **Bộ Mùa Hoa Sinh Sôi** | Thợ Mật Thần Tốc · Phấn Hoa Cuồng Nhiệt · Ấu Trùng Hoàng Kim | Thắng Công Thành / Thủ Wave tặng thêm `+1 Ấu Trùng` & `+8 Mật` |

---

## 5. Chuẩn Kỹ Thuật Mobile (Từ `awesome-gamedev-agent-skills`)
- **UI/UX:** `SafeAreaFitter` co `safeRoot` theo tai thỏ/nốt ruồi; `ButtonJuicePop` phản hồi chạm theo unscaled-time (tôn trọng *Giảm chuyển động*).
- **Game Feel (`BeeKingJuiceSystem`):** Trauma Camera Shake (Perlin, bình phương trauma), Hit-stop 42–62ms không can thiệp `Time.timeScale`, Hit-flash `MaterialPropertyBlock` (0 cấp phát material), Squash-Stretch và số sát thương pop-in/fade-out theo pool.
- **Audio (`ColonySound` + `BeeKingAudioBridge`):** Thanh âm lượng đường cong decibel (`v²`), Auto-Ducking `-6 dB` khi Nữ Hoàng nói / Boss ra chiêu, biến thiên cao độ `±8%`, nhạc chiến đấu thích ứng.
- **Hiệu năng & Dung lượng:** Object Pool cho đạn, VFX, thanh máu và nhãn nổi (`0` cấp phát HashSet/List mới mỗi frame trong `CombatArenaWorldView`); công cụ `BeeKing/Mobile/Apply Android Compression Preset (ASTC + Vorbis)` nén texture ASTC 6×6 & Vorbis audio.
