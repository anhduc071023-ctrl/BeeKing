VƯƠNG QUỐC MÙA HOA — ASSET PACK 04 / ORIGINAL BEE MATCH

Cài đặt (Unity 6, Built-in hoặc URP):
1. Backup project. Nếu đã dùng Pack 03, đổi tên hoặc chuyển thư mục Assets/FlowerKingdom cũ ra ngoài Assets để tránh trùng script và prefab cũ. Không xóa dữ liệu gameplay của bạn.
2. Copy toàn bộ Unity/Assets/FlowerKingdom vào Assets/FlowerKingdom của project. Không copy SourceBlender vào Assets.
3. Đợi Unity import và compile. Chọn Flower Kingdom > 0 - Build Original Bee LOD Prefabs để thử riêng bốn ong.
4. Chọn Flower Kingdom > 2 - Create Garden Demo để tạo toàn bộ 53 model phụ, 4 prefab ong gốc và scene Garden_Demo.unity trong Generated/Scenes. Công cụ có thể cập nhật các asset đã tạo trong Generated. Dùng scene thử trước khi đưa vào scene chính.
5. Kiểm tra Console, material cánh và Animator. Chọn LODGroup và thử Force LOD trong Inspector; thử từng clip, kiểm tra bone mapping. Trong Game view, dùng camera cận rồi lùi ra để kiểm tra chuyển LOD. Scene demo là bố cục thử mỹ thuật, không chứa gameplay hoàn chỉnh.

Bàn giao:
- 4 FBX gốc giữ nguyên bytes và 4 texture 1024x1024; 4 file Blender nguồn giữ nguyên, ngoài Assets.
- 8 FBX LOD mới: LOD1 bỏ phần lớn lông hình học nhỏ, giảm chi tiết hạt phấn; LOD2 bỏ toàn bộ lông hình học nhỏ và các mảnh gân cánh nhỏ, giữ các khối thân chính, UV, vật liệu, xương, animation data và skin weights. Không giảm topology thân chính hoặc giáp vệ binh nên chưa đạt 1–2 nghìn tam giác.
- 53 model phụ từ Pack 03 có palette cập nhật, 29 texture màu được tạo từ mẫu hạt/vân trong 4 atlas gốc. Mesh phụ vẫn là prototype; OBJ/GLB cập nhật màu vật liệu, texture đầy đủ được gán bằng Unity builder. Không phải PBR hoàn chỉnh.
- OriginalBeeBuilder.cs tạo prefab dùng xương gốc, gắn hai LOD skinned mesh theo đường dẫn xương, controller gồm các clip gốc. Để đổi clip trong gameplay dùng animator.CrossFade("tên clip", 0.1f). Importer giữ Rig Generic, thiết lập ASTC 6x6 Android, mipmap, tắt Read/Write, không dùng animation cho hai FBX LOD trong Unity vì chúng dùng xương gốc.
- 4 ong proxy đã bỏ khỏi manifest và bố cục scene. Tỷ lệ cả 4 ong giữ cùng đơn vị gốc; layout thử dùng tỷ lệ gần tương đương pack trước, cần chỉnh khi xem trong Unity.

LOD: Guard 23206/14086/10566; Queen 19246/10126/6606; Scout 19630/10510/6990; Worker 29794/11812/7374. Ngưỡng LODGroup 45%, 16%, 2.5% theo chiều cao tương đối màn hình; dưới 2.5% cull. Có thể điều chỉnh theo camera thật.

KIỂM TRA ĐÃ THỰC HIỆN: đọc lại 12 FBX binary, kiểm tra polygon index, UV index count, normals index count, material count, skin indices/weight sum, danh sách clip; xác minh hash 4 FBX gốc, kiểm tra đường dẫn manifest và layout. Chưa có Blender/Unity runtime trong phiên này; chưa kiểm tra import bằng FBX SDK, chưa chạy C# hoặc đo FPS Android. Chưa xác nhận hình ảnh render thực tế. Nếu Unity không import được FBX LOD, giữ 4 FBX gốc; file Blender nguồn vẫn nguyên vẹn. Tạo bản backup trước khi cập nhật.
