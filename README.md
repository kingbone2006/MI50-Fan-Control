# MI50 Fan Control

**v4.0.7 · Windows 10/11 x64 · Tiếng Việt / [English](#english)**

Điều khiển **một cổng quạt PWM trên bo mạch chủ** theo nhiệt độ GPU AMD. Dự án dành cho các hệ thống dùng Radeon Instinct MI50 hoặc Radeon Pro VII với quạt tản nhiệt gắn ngoài. Ứng dụng không điều khiển quạt tích hợp trên card qua ADL.

[**Tải bộ cài mới nhất / Download latest installer**](https://github.com/kingbone2006/MI50-Fan-Control/releases/latest/download/MI50FanControl_Setup.exe) · [Tất cả phiên bản / Releases](https://github.com/kingbone2006/MI50-Fan-Control/releases) · [Ghi chú v4.0.7](docs/RELEASE-v4.0.7.md)

## Tiếng Việt

### Cài đặt và chọn quạt

1. Cần Windows x64, quyền quản trị, driver AMD có ADL, bo mạch có Super I/O được hỗ trợ và cổng PWM điều khiển độc lập. Kiểm tra dây quạt 4 chân và chọn chế độ PWM trong BIOS.
2. Nếu nâng cấp, sao lưu `%APPDATA%\MI50FanControl\appsettings.json`. Thoát bản cũ **từ khay hệ thống** và tắt các chương trình khác đang ghi PWM. Nút X có thể chỉ ẩn cửa sổ.
3. Chạy `MI50FanControl_Setup.exe`. Bộ cài đã có .NET 8 và PawnIO Setup 2.2.0, không cần Internet để cài. Nếu PawnIO chưa có hoặc dưới 2.0, bộ cài sẽ cài hoặc nâng cấp. Khởi động lại Windows nếu được yêu cầu. Không cần SpeedFan.
4. Mở **Cài đặt & Phần cứng**, kiểm tra tên GPU, bo mạch, chip Super I/O và nhiệt độ. Trong **Quản lý quạt**, chọn đúng cổng GPU, chọn **Cố định** hoặc **Theo đường cong**, rồi **Lưu**. Cấu hình cũ dựa trên số thứ tự quạt không được dùng để cấp quyền điều tốc.
5. Khi GPU không tải, thử **Test 100% (5 giây)**. Kiểm tra PWM đọc lại, RPM trước/sau và quan sát trực tiếp quạt GPU, CPU, case. Chỉ chạy tải khi đã xác nhận đúng quạt và nhiệt độ an toàn. Để trả quyền điều khiển, chọn **BIOS** rồi lưu hoặc thoát ứng dụng từ khay.

> **Không có cổng hợp lệ được chọn thì không có lệnh PWM**, kể cả Test và bảo vệ quá nhiệt. Tên `Fan #N` không đảm bảo trùng số in trên bo mạch. Phần mềm khóa cổng có tên chứa `CPU` hoặc `PUMP`, không thể nhận ra mọi đầu cắm tên chung. Các quạt chung hub, splitter hoặc kênh điện không thể điều khiển riêng.

### Tính năng và giới hạn

- Đọc nhiệt độ, xung GPU và VRAM qua AMD ADL/PMLog. Khi có nhiều card AMD, kiểm tra tên adapter đang được theo dõi trước khi sử dụng. Không lấy tên sản phẩm làm tên thiết bị khi thiếu dữ liệu.
- Đường cong tùy chỉnh, làm mượt, độ trễ, giới hạn PWM và ghi đè thủ công. Test và bảo vệ quá nhiệt yêu cầu 100% trên cổng đã chọn, vượt giới hạn tối đa thông thường. Ngưỡng mặc định: 90°C. Không thay thế bảo vệ nhiệt của phần cứng.
- LibreHardwareMonitor 0.9.6 tùy chỉnh qua PawnIO, bao gồm thay đổi PWM cho ITE IT8772E. Hỗ trợ tùy chip, BIOS và cách đi dây. Đọc được RPM không đồng nghĩa ghi được PWM; giá trị đọc lại cũng không xác nhận quạt vật lý đã tăng tốc.
- Giao diện Việt/Anh, khay hệ thống, tùy chọn khởi động cùng Windows, nhật ký và kiểm tra cập nhật khi mở ứng dụng hoặc thủ công trong Cài đặt. **Kiểm tra và tải cập nhật cần Internet.**

### Ủng hộ dự án

Ở lần thứ hai mở giao diện, ứng dụng mời bạn ủng hộ qua QR OCB (tiếng Việt) hoặc Ko-fi (tiếng Anh). Bạn cũng có thể tặng một sao miễn phí: vào **Cài đặt → Ủng hộ MI50 Fan Control**, xem hướng dẫn, mở [dự án](https://github.com/kingbone2006/MI50-Fan-Control), đăng nhập và bấm **Star** một lần. Khi thấy **Starred** là xong. Bạn có thể đóng ngay. Lời mời không lặp lại và không ảnh hưởng đến việc điều khiển quạt. Bộ đếm chỉ lưu trên máy, bắt đầu từ bản 4.0.4.

### Phân biệt quạt đang quay và kênh PWM

Bộ đếm dựa trên RPM, không phải số đầu cắm vật lý. Cần hai mẫu RPM dương liên tiếp để xác nhận lần đầu. Trong **Quản lý quạt**, bật **Hiện cả các cổng chưa có tín hiệu RPM** để xem toàn bộ kênh. Cổng GPU đã lưu và quạt từng quay trong phiên vẫn được theo dõi. `0 RPM` khác với `—` (không có dữ liệu). Nếu cổng GPU từng quay nhưng không còn RPM trong ít nhất 5 giây khi PWM yêu cầu từ 30%, Dashboard cảnh báo và ghi log. Đây là cảnh báo kiểm tra, không tự đổi cổng hay tốc độ.

### Khi quạt không phản ứng

Chạy `sc.exe query PawnIO` trong Terminal. Nếu trạng thái không phải `RUNNING`, kiểm tra cài đặt driver và khởi động lại nếu cần. Nếu PWM thay đổi nhưng RPM không tăng, kiểm tra cổng, nguồn, dây điều tốc, hub và BIOS. Không thử lần lượt các cổng chưa xác định. Xem [hướng dẫn kiểm tra](docs/TEST-VI.txt) và `%APPDATA%\MI50FanControl\Logs\app.log`.

[Báo lỗi](https://github.com/kingbone2006/MI50-Fan-Control/issues) kèm phiên bản, GPU, bo mạch, chip, tên cổng, chế độ BIOS và kết quả Test. Xóa thông tin cá nhân khỏi log trước khi gửi. Gỡ ứng dụng qua Windows Settings → Apps; chọn gỡ sạch hoặc giữ dữ liệu. Sau khi gỡ thành công, bạn có thể chọn mở khảo sát Google Forms. PawnIO được giữ lại.

### Cập nhật và cài sạch

Mặc định OTA giữ cấu hình. Từ 4.0.5, chọn **Cài đặt sạch** nếu muốn xóa cả cấu hình, đường cong, nhật ký và bộ đếm ủng hộ. Sao lưu trước. Ứng dụng tải và kiểm tra bộ cài trước khi thoát. Khi xác nhận gỡ sạch trong Setup, bản cũ sẽ bị xóa trước khi mở giao diện cài mới. Không có hoàn tác nếu hủy sau đó. Chọn lại quạt GPU và thử khi không tải. OTA không mời khảo sát.

## English

MI50 Fan Control drives **one motherboard PWM header** from AMD GPU telemetry. It targets external cooling setups for Radeon Instinct MI50 and Radeon Pro VII, not onboard GPU fan controllers.

1. Use Windows 10/11 x64, administrator rights, an AMD driver with ADL and a supported Super I/O with an independent PWM header. Check the motherboard manual and BIOS PWM mode.
2. Back up `%APPDATA%\MI50FanControl\appsettings.json`, exit the previous version from the tray and close competing fan controllers. Run the [offline installer](https://github.com/kingbone2006/MI50-Fan-Control/releases/latest/download/MI50FanControl_Setup.exe). It includes .NET 8 and installs PawnIO 2.2.0 if missing or older than 2.0. Restart if prompted. SpeedFan is not required.
3. Confirm the monitored GPU and sensors in Settings. In Fan Manager select one verified GPU cooler header, choose Fixed or Curve and save. Legacy ordinal mappings are ignored. With no valid selection, neither Test nor emergency protection writes PWM.
4. At idle, run the five-second 100% test and physically verify which fan responds. CPU/PUMP name filters cannot identify generic headers. RPM indices can differ from PWM wiring. Shared splitters cannot be controlled independently. Do not load the GPU until cooling is verified.
5. Adjust the curve, smoothing, limits or manual override. The test and emergency mode (default threshold 90°C) request full duty regardless of normal limits. Select BIOS and save or exit via the tray to release control.

The counter tracks confirmed spinning RPM channels, not physical connectors. Show all headers in Fan Manager to inspect channels without RPM. The saved GPU header remains visible. A previously spinning GPU header with no rotation reported for at least 5 seconds at ≥30% requested PWM triggers a dashboard warning and log entry. No extra PWM writes are used for detection.

Hardware support varies by board and firmware. Check `sc.exe query PawnIO` and `%APPDATA%\MI50FanControl\Logs\app.log` for diagnostics. Updates use GitHub Releases and require Internet access. Windows Apps offers removal with or without user data and an optional exit survey. PawnIO stays installed. OTA preserves settings by default. Clean install permanently removes settings and logs after confirmation, without a survey. Back up first and reselect your GPU fan afterwards.

A one-time, optional support invitation appears on the second visible opening. For a free way to help, open **Settings → Support MI50 Fan Control**, follow the illustrated guide, sign in to GitHub and click **Star** once. **Starred** means you’re done. Background starts do not count. The counter stays on your PC.

## Build / Biên dịch

Windows x64, .NET 8 SDK, PowerShell, `tar.exe`. Download the official [PawnIO Setup 2.2.0](https://github.com/namazso/PawnIO.Setup/releases/tag/2.2.0) separately for **building**; do not commit it. From the repository root:

```powershell
.\build.ps1 -PawnIO "$HOME\Downloads\PawnIO_setup.exe"
```

The script verifies the driver installer hash, runs simulated fan tests, publishes the app, packages modified LHM source, checks embedded files and produces `artifacts\MI50FanControl_Setup.exe`. Run the script before opening the full solution: Setup consumes the published app. First restore needs NuGet access; add `-Offline` if dependencies and Windows runtime packs are cached. No driver is installed by the build. See [release procedure](docs/PUBLISH.md).

## Credits & license / Ghi công và giấy phép

Maintainer: **Vũ Quốc Hải (kingbone2006)** · [MIT](LICENSE) for project code. Thanks to [thinhmac1234-jpg and contributors](https://github.com/thinhmac1234-jpg/AMD-NVIDIA-FAN-CONTROLLER) for the PawnIO installer approach, and the LibreHardwareMonitor and PawnIO projects. Third-party components have [separate licenses](THIRD-PARTY-NOTICES.md).

[Support on Ko-fi](https://ko-fi.com/kingbone2006) · [Mã QR ủng hộ](assets/donate_qr.jpg)

