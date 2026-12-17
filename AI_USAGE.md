# Nhật ký sử dụng AI — phần booster

## 2026-12-17

- Công cụ: Codex, Unity CLI/Pipeline và DOTween đã có trong project.
- Yêu cầu: triển khai kế hoạch Undo, Super Undo, Shuffle, Magnet và quản lý số lượng bằng PlayerPrefs.
- AI hỗ trợ thiết kế và viết state/lịch sử dùng chung, các handler booster, inventory/store, solver runtime,
  animator, SO cấu hình, thanh UI và công cụ debug trong Editor.
- Luật V1: Undo không hồi sinh xe đã consume; Super Undo giữ tiến độ match; Shuffle bảo toàn màu và
  phải có lời giải với queue hiện tại; Magnet ghép đúng ba xe và hỗ trợ khay đầy.
- Tài nguyên hiệu ứng dùng lại các prefab/material của project; không lấy code booster từ game tham khảo.
- Kiểm tra đã chạy: các case logic và lưu dữ liệu bằng prefix riêng; Play Mode với normal win,
  Undo khi chèn giữa nhóm màu, Super Undo sau match, Shuffle khi queue có xe, Magnet cứu khay đầy,
  Magnet lấy xe kẹt, đường trả xe hẹp, bấm liên tiếp và hủy hiệu ứng khi reset.
- Mã kiểm tra logic có thể chạy lại tại `Tests/Boosters/BoosterLogicChecks.cs`.
- Kết quả: 10 nhóm logic, 12 nhóm Play Mode chính và 7 nhóm ca biên đều đạt; kiểm tra Painter trên 4 level đều đạt.
- Bản APK kiểm tra: chủ động hủy sau 11 phút biên dịch native IL2CPP; chưa nghiệm thu APK hoặc thiết bị thật.
- Có một warning cố ý khi tiêm lỗi animation để xác nhận dựng lại view từ state và không trừ lượt lần hai.
- Dùng skill computer-use để bấm Cancel ở hộp thoại build; thao tác mã nguồn/scene dùng Unity CLI/Pipeline.
- Chưa bật thưởng booster tự động theo level. Số lượng cấp đầu nằm trong SO, debug grant chỉ ở Editor.

Tài liệu này ghi nhận phần booster của phiên làm việc này; các lần dùng AI trước đó cần được ghi ở nhật ký tương ứng.
