VƯƠNG QUỐC MÙA HOA • MẶT CẮT HỐC NHÃN • BẢN 07
Đây là phần bổ sung cho RungSauMua_Macro_06.zip. Cảnh mở vào bên trong hốc nhãn; bản đồ rừng ở phía ngoài cửa tổ. Cả hai góc nhìn chia sẻ cùng một tổ, đồng hồ và hàng đợi.

CÀI VÀ XEM NGAY
1. Trong Unity 6 Built-in hoặc URP, cần có Assets/FlowerKingdom và Assets/JungleColony từ gói model 06. Chép thư mục Unity/Assets/HiveSection từ ZIP này vào Assets. Muốn dùng tiếng nở, xây xong, giao mật: nhập thêm gói âm thanh 06 trước bước 2.
2. Khi Unity biên dịch xong, chọn Flower Kingdom > 6 - Create Hive Cutaway. Công cụ dùng bản JungleClearing đầu tiên theo tên trong Assets/JungleColony/Generated, hoặc tạo vườn nếu thiếu. Cảnh kết hợp sẽ được lưu riêng tại Assets/HiveSection/Generated/HiveAndGarden.unity (thêm hậu tố nếu trùng).
3. Nhấn Play. Mặc định là TỔ MINH HỌA CẤP 2, với 12 ô mở, buồng chúa, xưởng, kho, buồng ấu trùng và trạm vệ binh. Có một lứa thợ đang ấp, còn 10 giây. Chạm “Ấu trùng” rồi “Xem gần” để quan sát. Chọn một lứa mới để xem đủ cả bốn hình thái. Ở giai đoạn nở, ong cắn nắp rồi rời ô; vệ binh sẽ về phía trạm.
4. Muốn thử từ đầu: dừng Play, chọn “Quản lý tổ” trong Hierarchy và bỏ chọn Start With Developed Hive, rồi chạy lại. Preset khởi đầu theo GDD có 1 chúa, 8 thợ, 2 trinh sát, 2 vệ binh, 20 mật, 8 phấn, 6 sáp. Hai preset có tiến độ thử riêng.
5. Có thể chạy riêng Flower Kingdom > 7 - Verify Hive Growth Rules để kiểm tra xây, đặt chỗ, nở đúng một lần khi tải tiến độ, chuyển hàng khi về tổ, điều kiện trạm gác và nâng lên 19 ô. Mục 6 tự gọi bộ kiểm tra này trước khi dựng cảnh.

TRONG TỔ
• Chạm nhãn phòng ở mặt bánh tổ để xem chức năng. Chạm dấu + liền kề phòng đã hoạt động để xây. Một thợ xây một phòng mỗi lúc.
• Buồng chúa: nâng từ 7 lên 12 rồi 19 ô, trần dân số 18/30/48. Mỗi buồng ấu trùng có một lứa đang nuôi và hai vị trí chờ. Mật, phấn và chỗ dân số được giữ ngay lúc nhận lệnh.
• 2 thợ: 4 mật + 2 phấn / 15 giây. 1 trinh sát: 3 mật + 2 phấn / 18 giây. 2 vệ binh: 6 mật + 4 phấn / 25 giây, cần trạm vệ binh đã hoạt động. Buồng chúa non: 12 mật + 8 phấn / 45 giây.
• Một mẻ sáp đổi 4 mật thành 2 sáp trong 10 giây. Kho mở rộng sức chứa. Trứng, ấu trùng, nhộng vít nắp và ong chui ra dùng mesh tách rời. Vòng đời rút gọn thành bốn khoảng bằng nhau để quan sát gameplay. Camera “Xem gần/Toàn tổ” đổi ngay, phù hợp màn hình dọc.
• Khi quần thể lớn, mô hình đi lại là đại diện: tối đa 6 thợ, 2 trinh sát và 3 vệ binh thường trực; HUD hiển thị quân số thật. Vệ binh di chuyển quanh trạm, thợ di chuyển giữa vùng cửa tổ và phòng. Ong vừa nở xuất hiện riêng rồi nhập đàn.
• Chế độ thử dùng cấp buồng chúa để mở phòng cấp cao, cho phép xem đủ nội dung mà không phải chạy toàn bộ chương. Viện chuyển dạng có mô hình và thẻ thông tin; sàn vũ điệu mở bản đồ. Cây đột biến, tự lặp tuyến, chuyển phòng, hủy lệnh, sự kiện chiến đấu và tách đàn thuộc hệ thống chiến dịch cần nối riêng.

NGOÀI VƯỜN
• Chọn Ra vườn. Gửi 4 thợ đi lấy 8 mật, hoặc dùng 1 trinh sát dò bãi phấn rồi dò đường tắt. Đội có mô hình hiển thị trên đường bay. Chuyến lấy phấn mang 8 phấn; hàng chỉ cộng khi đội quay về. Cảnh thử điều tối đa một đội ngoài tổ.
• Nút Về tổ chuyển về mặt cắt bất kỳ lúc nào. Tổ tiếp tục xây, ấp và huấn luyện khi bạn quan sát vườn. Cả hai góc nằm trong cùng một Unity scene nên chuyển góc không tải lại game.
• Tiến độ cục bộ dùng hai khóa thử FlowerKingdom.HiveSection07.developed và FlowerKingdom.HiveSection07.founder. Lưu sau lệnh, sau giao dịch, khi tạm ngưng và định kỳ. Thời gian dừng khi thoát. Đây là dữ liệu riêng của sa bàn, chưa nối với save chiến dịch của project.

MỸ THUẬT VÀ ĐỐI CHIẾU
• Source/HiveSection.blend chứa vỏ cây mặt cắt, ô sáp, trứng, ấu trùng, nhộng và nắp nở. Geometry/*.bytes chứa hình học đã xuất sẵn. Editor dựng mesh, vật liệu và prefab mà không cần cài Blender. Phòng và ong trưởng thành dùng trực tiếp các prefab của bộ 06.
• Ảnh kèm gói là ảnh dựng Blender của tổ cấp 2 và bốn hình thái phát triển; tỷ lệ hiển thị các mẫu nhỏ được phóng lên để dễ duyệt.
• Đã kiểm dữ liệu hình học, liên kết prefab nguồn, lưới ô và ảnh render. Môi trường bàn giao không có Unity Editor; chưa xác nhận Play Mode, chất liệu URP hay hiệu năng trên Android.
