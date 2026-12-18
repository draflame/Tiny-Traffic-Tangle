# Nhật ký sử dụng AI — Tiny Traffic Tangle

Công cụ chính: **ChatGPT/Codex**, kết hợp Unity CLI/Pipeline để sửa project và chạy kiểm tra. Bảng dưới tóm tắt quá trình hỗ trợ, các quyết định và phần hiệu chỉnh; lịch sử chi tiết ở [AI_USAGE.md](AI_USAGE.md).

| Việc | Công cụ | AI làm gì | Bạn phải sửa gì |
| --- | --- | --- | --- |
| Chọn game và kiến trúc | ChatGPT/Codex | So sánh cơ chế, đề xuất tách data, logic, view và config | Chọn Car Match, Unity và phạm vi tính năng phù hợp bài cá nhân |
| Dữ liệu level và sinh board | Codex | Viết enum, struct, LevelData SO, catalog và BoardGenerator | Chốt cách biểu diễn wall/floor/xe; yêu cầu bỏ hàng floor thừa và căn queue theo mép bãi |
| Đường đi và queue | Codex | Viết BoardState, tìm đường, queue chèn theo màu và ghép 3 | Xác nhận luật chèn cạnh xe cùng màu, cố định queue 7 ô và phản hồi xe bị kẹt |
| Tích hợp model xe | Codex | Điều chỉnh CarView và cấu trúc VisualRoot | Thay prefab Car_Prb; phát hiện lỗi pivot, xe chìm, không đổi màu và lật khi vào queue để sửa |
| Công cụ vẽ màn | Codex | Tạo Level Painter, validate, solver và Add to Catalog | Thiết kế/chỉnh bố trí màn; yêu cầu chống trùng catalog và load đúng grid khi chọn level cũ |
| Booster, economy và save | Codex | Viết Undo, Super Undo, Shuffle, Magnet, Coins, Lives, Revive và lưu tiến trình | Chốt luật trừ mạng khi rời/chơi lại lượt chưa thắng; đổi thưởng từ lần đầu sang mỗi lượt thắng |
| Animation và pooling | Codex, DOTween | Viết hiệu ứng chạy, consume, khói, Coins bay và pool theo prefab | Yêu cầu giữ đường thoát an toàn, giảm va vào wall và reset sạch pose/màu/tween khi tái sử dụng |
| UI và hình ảnh | ChatGPT Image Generation, Codex | Sinh bộ UI, tạo prefab panel và nối hiệu ứng popup | Chọn phong cách, font ICIELCADENA, tiếng Anh; yêu cầu sửa nền panel có vết và ẩn nút không dùng |
| Âm thanh và Settings | Codex | Mở rộng AudioHost, tạo cue SO, nối sự kiện và điều chỉnh import | Cung cấp bộ clip, xác nhận quyền sử dụng và chỉ định các loại âm thanh cần gán |
| Kiểm tra và tài liệu | Codex | Viết/chạy kiểm tra logic, Play Mode, pooling, UI và soạn README | Chốt nội dung báo cáo và giới hạn còn lại; build/cài thử Android vẫn là phần chưa xác nhận |

AI có tham gia viết code, không chỉ đưa ra gợi ý. Các kiểm tra tự động trong Editor không thay thế việc chơi thử và kiểm tra bản build trên thiết bị thật.
