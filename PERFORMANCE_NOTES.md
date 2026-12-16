# Kiểm tra hiệu năng multiplayer — 14/12/2026

Unity **6000.0.58f2**, Photon PUN **2.52**, URP **17.0.4**. Mốc trước sửa: Git `7eff12eb`.
Triệu chứng người chơi báo: giật/delay ngay khi cả hai vào trận, khác team.

## Những điểm đã sửa

1. **Hai đường đồng bộ cùng điều khiển root của nhân vật.** Cả hai prefab trong `Assets/Resources` quan sát cả `PhotonRigidbodyView` và `PhotonTransformView`. `JU_PhotonSetup` chỉ tắt Behaviour của RigidbodyView; mã `PhotonView.SerializeComponent`/`DeserializeComponent` vẫn gọi `IPunObservable` khi Behaviour đã tắt. Bản sửa loại RigidbodyView khỏi danh sách quan sát trên cả hai phía khi đã có TransformView. Root từ xa không dùng Rigidbody interpolation hoặc Animator root motion.
2. **Ragdoll bật lại vật lý của nhân vật từ xa.** `AdvancedRagdollController.StartAdvancedRagdollController` được gọi trễ và gọi `SetActiveRagdoll(false)`, trước đây đặt root `isKinematic = false`. Bản sửa giữ root từ xa kinematic cả khi khởi tạo và khi đứng dậy; vẫn giữ vật lý các xương khi ragdoll hoạt động.
3. **Highlight tăng chi phí render.** `Base_Player 2` có một submesh/một material: thêm material viền vào renderer sẵn có, bỏ renderer skinned thứ hai. `Base_Player` có hai submesh: giữ overlay riêng để phủ đủ mesh, dùng shared materials, đúng layer/bounds và tắt shadow/probe/motion vector của overlay. Shader viền chung tắt đổ/nhận bóng.
4. **Lịch sử đổi vũ khí tích lũy.** Chỉ giữ RPC buffered đổi vũ khí mới nhất cho từng PhotonView. RPC nhận trạng thái áp dụng vào inventory rồi cập nhật tham chiếu vũ khí/IK của controller. Cache component nhận RPC được bật để giảm tìm kiếm lặp lại.
5. **HUD tạo chuỗi mỗi frame.** Đồng hồ vòng đấu chỉ format chuỗi khi số giây đổi. Đồng hồ bom vẫn giữ phần trăm giây. GameManager không đọc room đã rời.

Các thay đổi nằm trong `JU_PhotonSetup.cs`, `AdvancedRagdollController.cs`, `PlayerTeamHighlight.cs`, `ValorantOutlineShader.shadergraph`, `PhotonManager.cs`, `GameManager.cs`, `MatchUIManager.cs`.

Giữ Photon PUN hiện có, quyền điều khiển nhân vật ở người sở hữu và luật round ở master. Project giới hạn hai người mỗi team. `PhotonManager.Awake` đặt SendRate **30/s**, SerializationRate **20/s** (PUN mặc định 10/s), cùng `UseRpcMonoBehaviourCache = true`. Fixed timestep **0,03 giây** và chất lượng đồ họa hiện có được giữ. Tốc độ gửi tăng cần được đo cùng băng thông trong trận thật; đây chưa phải kết quả benchmark.

**Cả hai người phải dùng bản build mới:** danh sách dữ liệu PhotonView đã thay đổi. Không trộn với bản build cũ.

## Kết quả đã kiểm tra

- Compiler C# đi kèm Unity: bản gốc và lượt sửa đầu đều exit **0**. Một lần chạy lại bằng response file cũ khi Package Manager đang import thất bại vì reference cache đã đổi; không phải lỗi source. Sau đó **Unity Editor thật biên dịch thành công**, `compilationFailed = false`, Console **0 errors**.
- Play Mode trên scene Game: một nhân vật local và hai nhân vật mang owner từ xa mô phỏng trong **Photon OfflineMode**. Kiểm tra bằng dữ liệu runtime qua Unity CLI, không qua ảnh hoặc logging thêm vào gameplay.
- Frame tăng **12363 → 12389** trong phép kiểm tra, xác nhận player loop đang chạy.

| Kiểm tra runtime | Kết quả |
|---|---|
| Nhân vật local | Controller bật, root không kinematic |
| Cả hai prefab owner từ xa | Controller tắt, root kinematic sau delayed initialization và sau `SetActiveRagdoll(false)` |
| Danh sách quan sát từ xa | `PhotonAnimatorView`, `PhotonTransformView`, `JU_PhotonSetup`; không còn RigidbodyView |
| Đổi vũ khí nhận qua RPC | Inventory và controller trỏ đúng cùng item, ID 0 trên cả hai prefab |
| Highlight mesh hai submesh | Một overlay, không đổ/nhận bóng |
| Highlight mesh một submesh | Hai material trên renderer gốc, **0 overlay renderer** |
| Đồng hồ tại 73 giây | Hiển thị `01:13`, **0 byte cấp phát cho 1.000 lần cập nhật cùng giá trị** |
| Console sau lượt chạy | Không thêm lỗi/cảnh báo; live Console 0 errors, 0 warnings |

Đã dừng Play Mode và tắt auto-tick; scene đang mở vẫn giữ trạng thái chưa lưu trước đó. Gói `com.unity.pipeline` chỉ được dùng tạm để kiểm tra; manifest và lockfile được khôi phục. Script kiểm tra và log nằm trong `Temp/PerformanceVerification`, không được đưa vào build và có thể bị Unity dọn ở lần mở tiếp theo.

## Phần còn cần đo trên bản build

Chưa đo FPS/CPU/GPU hoặc ping trước–sau trên hai máy thật. OfflineMode xác minh các nhánh xử lý owner từ xa, **không xác minh truyền gói giữa hai tiến trình**, mất gói, người vào muộn hay trải nghiệm qua nhiều round.

Đã build bản Windows 64-bit ngày 14/12/2026 tại `E:\DTU-Rivals\DTU-Rivals.exe`: BuildReport `Succeeded`, 0 errors, không bật Development Build/Script Debugging/Profiler. ZIP chia sẻ tại `E:\DTU-Rivals.zip`, 984.860.167 byte (939,24 MiB); kiểm tra toàn bộ ZIP bằng 7-Zip thành công, có đủ EXE/DLL/dữ liệu và không chứa thư mục Burst debug. Phép thử headless chỉ xác nhận khởi tạo engine, được dừng sau 15 giây; chưa xác minh đăng nhập hoặc trận online trong bản executable.

1. Build mới trên Unity 6000.0.58f2 và đưa cùng bản đó cho cả hai máy. Với bản phát hành, tắt Development Build, Script Debugging và Deep Profiling.
2. Để đo nguyên nhân nếu còn giật, tạo riêng Development Build có Autoconnect Profiler, không bật Deep Profiling. Dùng cùng map, độ phân giải và quality khi so sánh.
3. Ghi 30–60 giây cho từng tình huống: một người trong trận; hai người khác team cùng di chuyển; hai người bắn nhau; chết/respawn và chuyển round. Mục tiêu tham khảo 60 FPS tương ứng 16,7 ms/frame, phụ thuộc cấu hình máy.
4. Xem CPU Timeline, GC Alloc, GPU, số camera, batches và Photon ping/traffic trên cả hai máy. FPS thấp là chi phí dựng frame; FPS ổn mà đối thủ giật cần xem ping, mất gói và nội suy vị trí riêng.

Tài liệu đã đối chiếu: [Photon PUN — Optimization Tips](https://doc.photonengine.com/pun/current/gameplay/optimization), [Unity 6000.0 — Rigidbody.isKinematic](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Rigidbody-isKinematic.html). Hành vi serialize được xác nhận trực tiếp trong source Photon cài trong project.

Unity CLI 1.3.0 đã được tải vào thư mục Temp và xác thực SHA-256, không sửa PATH. CLI gợi ý có plugin Codex; skill Unity hiện có đã đủ cho lượt kiểm tra này nên không chạy `unity setup codex`.
