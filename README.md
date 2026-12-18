# Tiny Traffic Tangle (TTT)

Game giải đố dựng lại cơ chế chính của **Car Match**, thực hiện bằng **Unity 6000.3.13f1**, C# và DOTween. Đây là bài làm cá nhân có sử dụng AI hỗ trợ; xem [nhật ký AI](AI_LOG.md).

**Cách chơi:** Chọn xe có đường ra bãi để đưa vào khay 7 ô. Xe mới được chèn cạnh xe cùng màu; đủ 3 xe cùng màu sẽ được loại bỏ. Xe bị chặn không thể di chuyển. Dọn hết xe để thắng; khay đầy sau khi xử lý ghép thì thua. Có chơi lại và chuyển sang màn tiếp theo.

## 1. Bạn chọn game nào, và vì sao?

Tôi chọn **Car Match** vì đã có kinh nghiệm làm một vài game thuộc thể loại match-3. Cơ chế chọn xe, mở đường và ghép màu phù hợp để áp dụng kiến thức đã học, đồng thời có đủ phạm vi để thể hiện cách tổ chức code và dữ liệu: dữ liệu hóa level bằng ScriptableObject, công cụ vẽ màn trong Editor, animation bằng DOTween và tái sử dụng object bằng pooling.

## 2. Bạn làm được gì, chưa làm được gì?

**Đã làm:** gameplay kiểm tra đường ra, queue và ghép 3; 5 màn lưu riêng dưới dạng dữ liệu; thắng/thua, chơi lại và Next Level. Có Level Painter để vẽ/sửa màn, validate và kiểm tra lời giải; thêm màn qua LevelData và catalog mà không phải sửa logic gameplay.

Ngoài ra có Coins, mua booster, Revive, 5 Lives tự hồi theo thời gian; Undo, Super Undo, Shuffle và Magnet; lưu tiến trình và economy; Menu, Settings, âm thanh, hiệu ứng di chuyển/popup/Coins bay. Xe, Coins, floor, wall và border được pooling. Logic, view, animation và cấu hình được tách thành các script riêng.

**Chưa làm:** obstacle đặc biệt và các luật mở rộng tương ứng. Bản Android chưa được xác nhận bằng một lượt build/cài/test trên thiết bị thật.

## 3. Màn 5 khó hơn màn 1 ở chỗ nào? Bạn tăng độ khó bằng cách nào?

| | Màn 1 | Màn 5 |
| --- | --- | --- |
| Số xe | 9 | 24 |
| Số màu | 2 | 4 |
| Bố trí | Các hàng cùng màu, dễ nhận ra bộ 3 | Màu phân bố xen kẽ theo chiều sâu |
| Sức chứa khay | 7 | 7 |

Tôi tăng số xe, số màu và sự phụ thuộc vào thứ tự lấy xe, đồng thời giữ nguyên sức chứa khay. Ở màn 5, người chơi phải nhìn các lớp xe phía sau và cân nhắc những màu đang chiếm chỗ trong khay trước khi mở đường. Độ khó đến từ bố trí dữ liệu, không chỉ từ nhãn độ khó của màn.

## 4. Nếu có thêm 1 tuần, bạn làm gì trước tiên?

Tôi sẽ ưu tiên chuẩn hóa cấu trúc dữ liệu level và các object trên bàn cờ, tách rõ dữ liệu cấu hình, trạng thái và hành vi tương tác để dễ mở rộng cơ chế obstacle. Sau đó tôi sẽ triển khai thử một obstacle có thể cấu hình trong Level Painter, chẳng hạn xe bị khóa cần chìa, nhằm kiểm chứng thiết kế mà không phải sửa nhiều logic cũ. Thời gian còn lại dành cho playtest, cân bằng độ khó và kiểm tra APK trên thiết bị thật.

---

**Chạy mã nguồn:** Clone repo có Git LFS, mở bằng Unity phiên bản trên, mở `Assets/Scenes/Menu_Scene.unity` và bấm Play. Build Settings đã có Menu và Gameplay. [Nhật ký AI rút gọn](AI_LOG.md) · [Nhật ký chi tiết](AI_USAGE.md) · [Tài liệu kỹ thuật](Docs/)

**Tài nguyên:** Model xe — [Sketchfab (liên kết tham khảo)](https://sketchfab.com/search?q=sea&type=models).
