# Nhật ký sử dụng AI — phần booster

## 2026-12-18 — Popup panel và tài liệu nộp bài

- Nâng cấp UIPanelTween dùng chung, UIPanelState và config SO; nối Settings, Shop, Lives, Win/Lose, companion nhóm reward/Revive. Dùng unscaled time, khóa tương tác lúc chuyển động, hủy callback cũ, xử lý external disable và mở lại khi đang đóng.
- Test đạt: controller10, Menu5, Gameplay11; thắng/replay/Coins bay và save failure/retry vẫn đạt. Đã xem ảnh Win. Sửa wiring Lives riêng trong Menu sau test phát hiện thiếu reference. Chi tiết/giới hạn tại Docs/PANEL_TRANSITIONS.md.
- Soạn README một trang trả lời4 câu, so sánh dữ liệu màn1 (9 xe/2 màu) với màn5 (24 xe/4 màu); thêm kế hoạch chuẩn hóa level/object cho obstacle theo yêu cầu. Tạo AI_LOG.md bảng10 dòng và link Sketchfab tham khảo do người dùng cung cấp.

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

## 2026-12-17 — Bộ UI cartoon

- Công cụ: built-in imagegen, Unity CLI/Pipeline và Sprite Editor Data Provider API.
- Yêu cầu: bộ nút theo phong cách cartoon bóng, viền đậm từ ảnh tham khảo do người dùng cung cấp.
- AI tạo atlas RGBA mới với 20 sprite: bốn booster, settings/play/resume, sound/music bật tắt,
  các nút trống, badge tròn, coin, coin container, close và back.
- Có hai lượt sửa layout và làm sạch nền bằng imagegen. Không trích hình từ ảnh tham khảo.
- Import Sprite Multiple, đặt tên 20 subasset và border 9-slice cho nút trống/thanh coin qua Unity Editor API.
- Kiểm tra: đọc lại đủ 20 Sprite, tên đúng và PNG có alpha trong suốt. Không đổi scene/gameplay.
- Nguồn, prompt và cách sử dụng lưu tại `ArtSource/UI/README.md`.

## 2026-12-17 — Nối prefab nút booster

- Công cụ: Codex, Unity CLI/Pipeline, uGUI và DOTween có sẵn trong project.
- Nối `Booster_Button.prefab` và bốn instance do người dùng bố trí vào inventory/logic hiện có qua `BoosterButtonView`.
- Thêm `UIButtonTween`, `UIPunchTween` và hai config SO riêng, có thể tái sử dụng cho UI khác.
- Giữ icon, badge, font, layout và scale thiết kế; không thêm logic trừ lượt vào UI.
- Đã chạy chín nhóm Play Mode, kiểm tra raycast khi Lost, paused tween, disable/re-enable, trừ lượt một lần và quantity.
- Sửa ca pointer selection giữ scale hover sau khi nhả/thoát chuột, kiểm tra lại toàn bộ đạt.
- Kiểm tra ảnh dọc và khôi phục kích thước Game view, level, inventory, time scale sau test.
- Hướng dẫn tại `Docs/UI_FEEDBACK.md`; không tự commit.

## 2026-12-17 — Cửa sổ debug inventory

- Thêm UI Toolkit EditorWindow tại `TTT/Boosters/Inventory Debug`, cùng hệ UI với Level Painter.
- Có Current/New amount, Save từng loại, Save All và Reload; chỉ ghi PlayerPrefs khi bấm lưu.
- Tách debug service; thêm đọc không ghi cho PlayerPrefs store và API SetCounts để cập nhật runtime một lần.
- Play Mode cập nhật quantity/khả năng bấm ngay. Edit Mode lưu cho lần chơi sau, không sửa SO.
- Đạt 6 nhóm kiểm tra service riêng prefix; 6 nhóm UI Edit Mode; 8 nhóm UI Play Mode; 10 nhóm logic booster hiện có.
- Kiểm tra ảnh cửa sổ, khôi phục số lượng thật sau test và dừng Play Mode; chưa commit.

## 2026-12-17 — Độ khó của level

- Thêm enum `LevelDifficulty` riêng: Normal = 0, Hard = 1, SuperHard = 2.
- Thêm field/property vào LevelData, truyền qua LevelDraft và dropdown Difficulty trong Level Painter.
- Hỗ trợ lưu, Save As, mở lại, đổi màn, New, dirty tracking và Undo/Redo; chuẩn hóa snapshot draft cũ thiếu field mới.
- Đạt tám nhóm kiểm tra qua Unity Editor với asset tạm; cả bốn màn cũ đọc Normal và không bị sửa dữ liệu.
- Chưa nối phần thưởng Coins; độ khó do designer chọn, solver vẫn chỉ kiểm tra lời giải.

## 2026-12-17 — Economy V1

- Triển khai Coins, thưởng thắng lần đầu theo LevelDifficulty, mua booster bằng Coins và Revive.
- Tách config SO, DTO/save repository, transaction/wallet/shop/reward services, controller và UI riêng file.
- Import số lượng booster PlayerPrefs một lần sang save JSON chung, giữ nguyên số 0; giao dịch lưu Coins và booster cùng snapshot.
- Tạo EconomyHUD prefab và gán scene: Coins, shop modal, Revive trên Lost, reward/retry trên Won.
- Revive tái sử dụng return planner/animation, trả ba xe gần nhất, tăng giá trong lượt và dùng khóa Resolving chung.
- Cập nhật debug booster sang nguồn save chung, thêm `TTT/Economy/Debug` cho Coins và reset claim khi test.
- Đã qua 20 nhóm logic/save, 17 nhóm gameplay UI và 9 nhóm hồi quy nút booster; kiểm tra ảnh HUD/shop/Lost/Won.
- Kiểm tra thêm cửa sổ debug: 4 nhóm Edit Mode và 5 nhóm Play Mode, cả Coins và booster dùng chung JSON, không sửa legacy keys.
- Sửa ID trùng trên Level_2/Level_3 thành level_2/level_3; thêm chặn lưu LevelId trùng trong Painter. Bốn nhóm kiểm tra identity đạt.
- Chưa thêm Lives, Ads, IAP hoặc nhiệm vụ. Chưa build/kiểm tra thiết bị; chưa commit.

## 2026-12-17 — Lives

- Theo lựa chọn người dùng: trừ mạng khi bỏ/chơi lại một lượt đã có thao tác hợp lệ và chưa thắng; Revive giữ lượt đó.
- Thêm LivesConfig riêng: tối đa 5, hồi 1 mỗi 30 phút, hồi đầy 200 Coins; tách clock/service/controller/save/view/Editor tool riêng file.
- Lưu schema v2 trong file JSON chung; migrate v1 cấp 5 mạng một lần và giữ nguyên Coins/booster/claims.
- Hồi offline bằng UTC, giữ phần thời gian dư, không tích lũy khi đầy; lưu dấu lượt/pause để khôi phục lượt bị ngắt đúng một lần.
- Thêm HUD/popup refill, khóa input cả UI và API khi hết mạng, ghi trạng thái bắt đầu trước khi nhận hành động.
- Thêm `TTT/Lives/Debug` để chỉnh count và giả lập hồi mạng không sửa giờ máy.
- Kiểm tra: 23 nhóm logic Lives; 16 nhóm Play Mode; 5 nhóm debug mỗi Edit/Play; thoát/mở lại không trừ lặp; 20 nhóm economy hồi quy.
- Đã xem ảnh HUD/popup/debug. Khôi phục dữ liệu test về 5 Lives, giữ nguyên 200 Coins và số booster ban đầu. Chưa commit/build APK.

## 2026-12-17 — Bộ nút UI bổ sung

- Dùng built-in imagegen tạo riêng 6 PNG nền trong suốt: Home, Revive, Lives, Shop, Pause, Restart.
- Lưu vào Assets/Textures; hình gốc và alpha giữ nguyên, cắt vùng Sprite qua metadata Unity.
- Prompt và cấu hình import ghi tại ArtSource/UI/ADDITIONAL_BUTTONS.md.
- Tái sử dụng atlas có sẵn cho Settings/Play/Resume/âm thanh; chưa thay UI hoặc thêm chức năng Settings/Menu.

## 2026-12-17 — Bộ asset panel

- Dùng built-in imagegen tạo khung panel Settings, Win, Lose và Base đồng bộ style UI hiện có.
- Sửa bản sinh có lỗ alpha giữa panel bằng imagegen; giữ riêng các bản nháp ngoài repo.
- Lưu PNG tại Assets/Textures, import Sprite riêng tên, Base có border 9-slice; không chỉnh pixel bằng script.
- Ghi prompt và hướng dẫn Image Simple/Sliced tại ArtSource/UI/PANELS.md; chưa thay scene/prefab hoặc nối logic popup.

## 2026-12-17 — Menu, Settings và âm thanh

- Commit mốc Lives + bộ asset UI trước khi triển khai: c6535ac.
- Tạo Menu_Scene đầu build list: Play, Coins, Shop và Lives; nhớ catalog entry vừa tải. Gameplay vẫn mở trực tiếp được.
- Tạo prefab SettingsUI dùng chung, toggle Music/Sound và master volume lưu PlayerPrefs; config SO, DTO, store, service, audio host, navigation và view tách file.
- Dùng asset UI AI đã tạo, thêm popup DOTween chạy unscaled và safe area; ẩn nút Shop/Lives trong Gameplay, giữ popup hết mạng/Revive.
- Nút Home lưu kết thúc lượt qua Lives trước khi đổi scene, không chuyển nếu lưu lỗi; ngăn trừ lặp, giữ luật thắng/untouched không mất mạng.
- AudioConfig có slot nhạc Menu/Gameplay, click, xe chạy, thắng/thua; chưa có clip nên hiện im lặng.
- Kiểm tra: 11 nhóm Settings; 23 nhóm runtime Menu/Settings; 23 Lives + 20 Economy hồi quy; mở trực tiếp Gameplay; kiểm tra ảnh popup. Console không có lỗi.
- Khôi phục save/prefs sau test, dừng Play Mode và mở Menu scene. Chưa build APK/Web; phần triển khai mới chưa commit.

## 2026-12-18 — Tách nhóm manager trong Gameplay

- Tách Level thành GameplaySystems prefab với BoardSystem, LevelManager, BoardManager, InputManager, AnimationManager, BoosterManager, SessionManager, EnvironmentManager và SceneManager.
- Giữ BoardRoot/Queue/anchor hiệu ứng trong Views; prefab không chứa map/xe/slot được sinh sẵn, UI và service lưu bền vẫn riêng.
- Thay liên kết GetComponent xuyên nhóm bằng serialized references, remap các UI/presenter hiện có và giữ config/scene override.
- Thêm nhãn Config/Dependencies trong Inspector; camera input có fallback MainCamera để dùng prefab ở scene mới.
- Sửa lưu reference preview trong prefab instance và dọn preview cũ khi thiếu reference, tránh sinh chồng map/collider sau khi mở lại scene.
- Kiểm tra prefab wiring, 8 nhóm save/reload preview, 14 nhóm runtime prefab độc lập gồm 4 booster/Revive/consume và 23 nhóm Menu/Settings.
- Giữ nguyên dữ liệu level/UI/render settings đang sửa của người dùng; tài liệu tại Docs/GAMEPLAY_HIERARCHY.md. Chưa commit/build.

## 2026-12-18 — Label level trong GameplayCanvas

- Thêm LevelTitleView trên LevelText trong prefab GameplayCanvas; gán TMP_Text nội bộ và LevelCatalogLoader ở scene Gameplay.
- Thêm event LevelLoaded để cập nhật dạng Level 5 theo catalog index + 1, không phụ thuộc tên file SO.
- Đạt 6 kiểm tra Play Mode: vào màn, tải màn 4, Next sang 5, chơi lại, tải sai index và bật lại view; Console không lỗi.
- Khôi phục save/progress sau test, dừng Play Mode; chưa commit.

## 2026-12-18 — UI thắng/thua bằng asset panel

- Cập nhật LevelResultUI prefab dùng Panel_Win/Panel_Lose, giữ đúng tỉ lệ, căn tiêu đề/nội dung/nút và thêm mặt nền kín để dễ đọc.
- Giữ các Button/callback Next Level, Replay, Revive và retry reward; dùng lại atlas nút và UIButtonTween config.
- Thêm ResultActionsLayout để căn nhóm Revive/thưởng của EconomyHUD theo slot trong panel, giữ Canvas và logic economy cũ.
- Kiểm tra Play Mode bằng thắng/thua thật: Next, chơi lại và trừ mạng đúng, Revive trừ Coins, màn hoàn thành catalog và pointer raycast của nút.
- Xem ảnh Win/Lose, Console không lỗi. Khôi phục save/backup/progress sau test; chưa commit/build.

## 2026-12-18 — Result UI V2: asset sạch, ribbon, illustration, English

- Dùng built-in imagegen tạo 3 khung rỗng sạch, 2 ribbon, 2 minh họa thắng/thua và 1 nút Next; thay 4 PNG panel cũ, giữ GUID/sprite identity. Trung tâm frame alpha 0, không còn ring dơ.
- Tạo prefab chữ WIN/LOSE bằng đúng ICIELCADENA SDF, prefab nút icon Home/Replay/Next và material preset cho body/heading; không dùng AI để mô phỏng font.
- Thêm ResultVisualConfig SO; bố trí ribbon + minh họa + nội dung tiếng Anh, hàng ngang 3 nút vuông chỉ icon. Next hiện nhưng khóa khi thua/hết màn.
- Nối Home vào SceneFlow/Lives; giữ Next, Replay, Revive và retry reward. Điều hướng chờ lưu thưởng thành công.
- Sửa lớp nền Settings/Menu Shop đi kèm frame xanh mới; UI fill bảo đảm popup kín nền, giữ hình nguyên gốc imagegen.
- Kiểm tra Win/Lose/Next/Replay/Revive, kết thúc catalog, font identity, button geometry/raycast, Home thắng không trừ mạng và Home thua trừ 1, lỗi lưu thưởng và Retry.
- Đã xem ảnh, Console không lỗi; khôi phục save/backup/progress sau test. Prompt tại ArtSource/UI/RESULTS_V2.md. Chưa commit/build.

## 2026-12-18 — Ẩn nút điều hướng không khả dụng

- NavigationRow dùng SetActive(false) thay vì hiển thị nút bị disable; HorizontalLayoutGroup tự căn giữa các nút còn lại.
- Giữ guard cho Next/Replay/Home và bỏ focus khỏi nút vừa ẩn; cập nhật kiểm tra/tài liệu theo trạng thái active.

## 2026-12-18 — Lưu tiến trình level và công cụ debug

- Yêu cầu: lưu màn hoàn thành, chọn cách lưu ID/index, load Gameplay theo tiến trình và tool debug/reset.
- Thêm completedLevelIds vào JSON save hiện tại, tách khỏi rewardedLevelIds; migrate save cũ một lần từ các ID từng nhận thưởng. Không suy diễn hoàn thành từ PlayerPrefs LastLevel cũ.
- LevelProgressService xác định màn đầu tiên chưa hoàn thành theo catalog; thêm/đổi thứ tự màn vẫn giữ tiến trình theo ID. EconomyHost cung cấp service; thắng ghi hoàn thành và thưởng Coins trong cùng transaction, giữ guard retry khi save lỗi.
- Menu Play load theo tiến trình, hết màn hiện thông báo và replay màn cuối. Gameplay mở trực tiếp có tùy chọn Use Saved Progress On Start. SceneFlow giữ quy tắc Lives khi chuyển màn.
- Thêm cửa sổ UI Toolkit TTT/Levels/Progress Debug: chọn catalog/màn, đánh dấu hoàn thành/chưa hoàn thành, reset và mở màn trong Play Mode. Reset giữ Coins, Lives, booster và reward claims. Tách class/file, bổ sung Docs/LEVEL_PROGRESSION.md.
- Kiểm tra: 28 progression + 20 Economy + 23 Lives + 16 runtime scene checks đạt; xem capture cửa sổ editor. Compile thành công, không lỗi runtime mới. Đã sửa lỗi thiếu namespace trong lần compile đầu.
- Runtime test dùng fixture tạm; đóng debug window, dừng Play Mode rồi khôi phục JSON và .bak đúng hash trước test; không lưu/ghi đè scene đang sửa. Cập nhật restore trong các runtime test cũ để giữ cả completion flags. Chưa commit.

## 2026-12-18 — Thưởng mỗi lượt thắng và hiệu ứng Coins bay

- Yêu cầu: sửa thắng không cộng tiền, thêm Coins bay từ panel thắng lên HUD.
- Tìm thấy luật first-clear cũ chặn thưởng khi replay. Đổi LevelRewardService sang thưởng mỗi lượt thắng theo difficulty, thêm GameSession.RewardRunId và rewardedRunIds trong JSON để retry/callback lặp không trả tiền hai lần. Giữ completion và lịch sử LevelId cũ, tương thích save thiếu field mới.
- Thêm LevelRewardPresentation, CoinFlightView và CoinFlightConfig SO riêng; Coins bung nhẹ rồi bay cong bằng DOTween unscaled, không chặn click. CoinsView giữ phần tiền chưa trình diễn, tăng số/nảy theo coin tới nơi và đối chiếu số dư thật khi xong.
- Save thành công trước khi chạy hiệu ứng; lỗi save không cộng/không bay. Reset/Replay/Next/disable hủy tween và dọn coin, đồng bộ HUD về ví đã lưu. Listener trình diễn lỗi không được chặn lưu tiền.
- Nối sẵn EconomyHUD prefab và Gameplay scene, thêm origin coin trong panel và canvas hiệu ứng riêng; giữ Menu scene đang sửa. Config tại Assets/ScriptableObjects/UI/CoinFlightConfig.asset. Cập nhật tài liệu economy/progression/debug theo luật thưởng mới.
- Xác minh: Economy 20, Progression 28, WinReward 12 kiểm tra logic đạt; test thật màn đã nhận thưởng vẫn +100, HUD giữ 1000 trong khi ví đã lưu 1100 rồi tăng tới đúng số dư. Đã xem ảnh coin đang bay và khi hoàn tất.
- Runtime test thêm replay lần hai nhận tiền, hủy hiệu ứng khi replay, lỗi save không chạy hiệu ứng, retry đúng một lần và timeScale 0 vẫn hoàn tất. Lỗi fixture thiếu xe/exit trong test thuần đã sửa bằng level hợp lệ; không có lỗi runtime mới.
- Đã dừng Play và khôi phục JSON cùng .bak khớp SHA256 trước test. Source dựng UI/test ở AgentScripts và Tests; ảnh local trong Temp. Chưa commit.

## 2026-12-18 — Lõi pooling và pool Coins

- Yêu cầu: triển khai lõi pooling theo prefab, pool coin và nối vào hiệu ứng bay hiện tại; tách class/config SO thành file riêng.
- Thêm PoolConfig/PoolEntry, PoolService, PrefabPool bọc UnityEngine.Pool.ObjectPool, PooledInstance, PoolLease, PoolScope và IPoolable. Prewarm đúng số instance; giới hạn lượng inactive; chặn handle cũ, trả nhầm pool/trả hai lần; thu hồi theo scope dù đổi parent.
- Thêm CoinPoolLifecycle và FlyingCoin prefab. GameplaySystems có PoolManager + PoolRoot inactive, SO GameplayPoolConfig prewarm 12/max inactive 30. Runtime dùng reference scene rõ ràng, pool giải phóng theo Gameplay scene.
- CoinFlightView lấy coin inactive, cấu hình rồi activate; trả pool khi tới HUD, Stop/disable/reset/scene unload. Các tween/callback kiểm tra playback và lease version; giữ nguyên thưởng, HUD, thời gian unscaled và đường bay.
- Đọc hướng dẫn Unity đang dùng: scripts.md, editor-lifecycle-and-observability.md và UICanvas.md. Builder loại GeneratedEnvironment do ExecuteAlways tự tạo khi mở prefab; giữ manager prefab không chứa preview.
- Kiểm tra đạt: Gameplay prefab 123, core pool 17, pooled coin 12; các lượt bay dùng lại đúng instance ID và TotalCreated giữ 12 → 12. Test Home giữa hiệu ứng dọn sạch, không callback cũ, quay lại Gameplay prewarm mới đúng 12.
- Test thật thắng/replay, hủy khi replay, lỗi save không bay, retry đúng một lần và timeScale 0 đều đạt. Đã xem ảnh Temp/PooledCoinFlight.png; Console không có lỗi mới.
- Dừng Play, khôi phục save JSON và .bak đúng hash trước test, giữ Menu scene đang sửa. Tài liệu Docs/POOLING.md và source dựng UI/test riêng; chưa commit.

## 2026-12-18 — Pool xe, consume/booster và reset sạch

- Yêu cầu: pool xe, nối consume/Undo/Super Undo/Magnet/reset; dọn màu, VisualRoot, khói và tween; tách các class/config.
- Thêm CarViewScope, CarPoolLifecycle, CarViewHandle thành file riêng; thêm CurrentLease/IsPoolOwned vào PooledInstance. Lifecycle giữ pose prefab và bánh, reset cell/material/tint/property block/độ tối, collider/renderer, feedback, smoke và tween khi trả/lấy lại.
- BoardGenerator sở hữu scope theo từng thế hệ board, kể cả xe đổi parent sang queue/đang chạy. Dựng board mới trong PendingBoard, rollback scope mới khi lỗi; báo clear để dừng coroutine/tween trước khi trả scope cũ. Sửa trường hợp clear fallback tìm nhầm root mới khi chưa có board cũ.
- QueueView trả xe về scope sau consume và khi clear, kể cả xe tạm unregister còn nằm trong hierarchy queue. Magnet/DeleteCarView và phục hồi board/queue đều dùng factory pool. Undo/Super Undo/Revive giữ nguyên instance và lease. Thêm guard phiên sử dụng cho move/return/Magnet/Shuffle/queue và pose restore.
- Gắn lifecycle/PooledInstance vào Car_Prb, giữ nguyên model/material/pivot; nối reference nội bộ GameplaySystems. GameplayPoolConfig thêm entry xe prewarm/max inactive 48 để đủ hai board 24 xe cùng tồn tại lúc chuyển màn; Coins vẫn entry cũ. Không thêm một nguồn cấu hình prefab xe trùng lặp.
- Kiểm tra đạt: 35 luồng pool xe, 8 lifecycle/reset hình ảnh, 6 Editor preview, 125 prefab; 14 nhóm gameplay cũ gồm cả 4 booster và Revive vẫn đạt. Test reset giữa drive, Undo, Super Undo, consume và Magnet rồi tái sử dụng instance không bị callback cũ; tổng xe tạo ra 48 → 48.
- Test Home có cả xe trên board và queue dọn đủ 9 xe và pool scene; Editor preview chạy trong scene additive tạm, không ghi đè scene đang sửa. Console không có lỗi mới. Dừng Play và khôi phục JSON + .bak đúng SHA256 trước test.
- Source dựng config/prefab: AgentScripts/BuildCarPooling.cs; hướng dẫn cập nhật Docs/POOLING.md. Chưa commit.

## 2026-12-18 — Pool floor, wall và border

- Yêu cầu: pool terrain, nối BoardGenerator/reset/Next, tách class/config riêng.
- Thêm TerrainViewScope, TerrainPoolLifecycle; floor/wall/border dùng các entry riêng trong GameplayPoolConfig hiện tại, không thêm nguồn prefab/config trùng lặp. Lifecycle reset transform/model pose, shared materials/property block, renderer/collider và tween.
- BoardGenerator dựng scope terrain theo từng board, cấu hình rental inactive rồi activate; Clear trả scope trước khi hủy hierarchy, lỗi staging chỉ rollback scope mới. Scale tile luôn tính từ prefab, border gán kích thước tuyệt đối; giữ lối ra/viền cũ. Preview Editor vẫn unpooled.
- Builder BuildTerrainPooling thêm lifecycle vào ba prefab và tính prewarm theo catalog x2: floor72, wall138, border62; giữ scene đang sửa.
- Đạt 27 kiểm tra runtime/20 board builds với hai bộ cell size và border dimensions, reset, rollback và Next qua nút thắng thật; tổng tạo terrain giữ 72/138/62. Lifecycle đạt15 kiểm tra, Home giải phóng mọi terrain. Đã xem Temp/PooledTerrainBoard.png.
- Regression: car pool35, gameplay14 nhóm, prefab125, Editor preview6 đều đạt. Compile thành công, Console không lỗi mới. Đã dừng Play và khôi phục JSON/.bak đúng hash, giữ dirty Menu scene. Chưa commit.

## 2026-12-18 — Audio manager và bộ cue gameplay

- Yêu cầu: thêm Menu/Gameplay music, active/passive car click, button, coin, Shuffle, Magnet, Lose, Enter Level, Level Change, Win, Undo, Car Match.
- Người dùng xác nhận bộ Audio Clips có quyền dùng; gán clip hiện có. Mở rộng AudioHost/AudioServices sẵn có, không tạo singleton thứ hai; giữ PlayerPrefs Settings, hai source Music/SFX, mute độc lập và master volume.
- Tách SoundCue enum và SoundCueDefinition SO thành script riêng; tạo13 cue asset riêng (bao gồm SuperUndo), clip/gain/cooldown có thể chỉnh. AudioConfig giữ hai nhạc nền, music gain và cue catalog. Undo/SuperUndo dùng chung clip hiện có nhưng hai SO độc lập.
- SceneAudioController nối sự kiện click xe hợp lệ/bị kẹt, booster thành công, consume, coin tới HUD, load màn và thắng/thua. Bỏ phát CarMove theo mọi trạng thái Resolving; dọn SFX khi reset/chuyển scene, giữ một manager xuyên scene.
- SFX dùng DecompressOnLoad/preload, nhạc Streaming, Vorbis quality0.75; thay importer qua API Editor. Không sửa mixer hay volume hệ điều hành. Đã đọc scripts.md của package để chạy authoring/test; code setup trong AgentScripts/BuildAudioCues.cs.
- Test thật21 kiểm tra ghi nhận đủ13 cue, chuyển nhạc, toggle/volume/cooldown, một AudioListener và dữ liệu clip có tín hiệu; về Menu giữ một AudioHost và nhạc Menu hoạt động. Settings11 và prefab129 đạt.
- Lần kiểm tra đọc PCM đầu dùng clip đang Streaming nên GetData báo lỗi; đã sửa import SFX và chạy lại đạt. Builder cũng sửa preload sang SampleSettings phù hợp Unity6.3. Không thêm log kiểm tra vào runtime scripts.
- Đã dừng Play, khôi phục JSON/.bak đúng SHA256 trước test và settings audio; giữ Menu scene đang sửa. Chưa test nghe trên loa/device/build. Docs/AUDIO.md ghi rõ nguồn clip theo xác nhận người dùng và mapping. Chưa commit.
