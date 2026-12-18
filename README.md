<div align="center">

# 🌀 AMD MI50 / Radeon PRO VII Fan Controller

**Phần mềm điều khiển quạt bo mạch chủ & Giám sát nhiệt độ thời gian thực cho AMD Instinct MI50 / Radeon PRO VII**
*Motherboard Fan Controller & Real-Time Hardware Telemetry Monitor for AMD Instinct MI50 / Radeon PRO VII*

---

[![GitHub Release](https://img.shields.io/github/v/release/kingbone2006/MI50-Fan-Control?style=for-the-badge&color=0078d4&logo=github)](https://github.com/kingbone2006/MI50-Fan-Control/releases/latest)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%7C%2011%20(64--bit)-0078d4?style=for-the-badge&logo=windows)](https://github.com/kingbone2006/MI50-Fan-Control)
[![.NET](https://img.shields.io/badge/.NET-8.0%20WPF-512bd4?style=for-the-badge&logo=dotnet)](https://dotnet.microsoft.com/download/dotnet/8.0)
[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support-FF5E5B?style=for-the-badge&logo=ko-fi&logoColor=white)](https://ko-fi.com/kingbone2006)
[![License](https://img.shields.io/badge/License-MIT-green?style=for-the-badge)](LICENSE)

<br/>

[![Moe Visitor Counter](https://count.getloli.com/@kingbone2006-MI50-Fan-Control)](https://github.com/kingbone2006/MI50-Fan-Control)

<br/>

### 🚀 TẢI XUỐNG BỘ CÀI ĐẶT / DOWNLOAD INSTALLER

[![Direct Download](https://img.shields.io/badge/TẢI_XUỐNG_NGAY_(DIRECT_DOWNLOAD)-MI50FanControl__Setup.exe-brightgreen?style=for-the-badge&logo=windows&logoColor=white)](https://github.com/kingbone2006/MI50-Fan-Control/releases/latest/download/MI50FanControl_Setup.exe)

[📦 **Xem tất cả bản phát hành (All Releases)**](https://github.com/kingbone2006/MI50-Fan-Control/releases)

---

**[🇻🇳 Tiếng Việt](#-tiếng-việt)** | **[🇬🇧 English](#-english)**

</div>

---

# 🇻🇳 Tiếng Việt

## 📖 Giới thiệu
**MI50 Fan Control** là phần mềm chuyên dụng hỗ trợ điều khiển tốc độ quạt tản nhiệt bo mạch chủ gắn ngoài dành cho card đồ họa **AMD Radeon Instinct MI50** (bao gồm các phiên bản mod BIOS **Radeon PRO VII 16GB**).

Điều khiển **một cổng quạt PWM trên bo mạch chủ** theo nhiệt độ GPU AMD. Dự án dành cho các hệ thống dùng Radeon Instinct MI50 hoặc Radeon Pro VII với quạt tản nhiệt gắn ngoài. Ứng dụng không điều khiển quạt tích hợp trên card qua ADL.

**v4.0.7** · [Ghi chú phát hành / Release notes](docs/RELEASE-v4.0.7.md)

---

## ✨ Tính năng nổi bật

### 1. 🌡️ Giám sát thông số AMD GPU theo thời gian thực
* Đọc thông số từ driver AMD qua ADL/PMLog:
  * **GPU Core Temperature:** Nhiệt độ nhân GPU thực tế (°C).
  * **GPU Engine Clock:** Xung nhịp xử lý GPU (MHz).
  * **VRAM Clock:** Xung nhịp bộ nhớ đồ họa (MHz).

Nếu máy có nhiều GPU AMD, hãy kiểm tra tên card đang được theo dõi trước khi chạy tải.

### 2. 🌀 Điều khiển quạt bo mạch chủ & Nhận diện Chip ĐỘNG (Dynamic Detection)

* Tên GPU, bo mạch chủ và chip Super I/O được lấy từ hệ thống.
* LibreHardwareMonitor 0.9.6 tùy chỉnh qua PawnIO, bao gồm thay đổi PWM cho ITE IT8772E. Hỗ trợ tùy chip, BIOS và cách đi dây. Đọc được RPM không đồng nghĩa ghi được PWM; giá trị đọc lại cũng không xác nhận quạt vật lý đã tăng tốc.

#### Phân biệt quạt đang quay và kênh PWM

Bộ đếm dựa trên RPM, không phải số đầu cắm vật lý. Cần hai mẫu RPM dương liên tiếp để xác nhận lần đầu. Trong **Quản lý quạt**, bật **Hiện cả các cổng chưa có tín hiệu RPM** để xem toàn bộ kênh. Cổng GPU đã lưu và quạt từng quay trong phiên vẫn được theo dõi. `0 RPM` khác với `—` (không có dữ liệu). Nếu cổng GPU từng quay nhưng không còn RPM trong ít nhất 5 giây khi PWM yêu cầu từ 30%, Dashboard cảnh báo và ghi log. Đây là cảnh báo kiểm tra, không tự đổi cổng hay tốc độ.

### 3. 📈 Tùy chỉnh đường cong quạt thông minh (Fan Curve Editor)
* Tự do chỉnh sửa các mốc nhiệt độ (°C) $\to$ tốc độ quạt (%).
* Tích hợp thuật toán **Làm mượt (Smoothing)** và **Độ trễ nhiệt (Hysteresis)** giúp quạt tăng/giảm tốc êm ái, tránh hiện tượng rú quạt khi nhiệt độ GPU thay đổi ngắn hạn.

### 4. 🛡️ Chế độ bảo vệ quá nhiệt khẩn cấp

* Khi nhiệt độ GPU đạt ngưỡng đã đặt (mặc định 90°C), phần mềm yêu cầu **100% PWM trên cổng GPU đã chọn**. Các cổng khác không nhận lệnh này. Chế độ Test và bảo vệ nhiệt có thể vượt giới hạn PWM thông thường.

### 5. 🎛️ Quản lý quạt linh hoạt (Fan Manager)
* Đặt tên tùy chỉnh cho từng cổng quạt (Quạt thổi MI50, Quạt hút case...).
* Chọn một cổng cho quạt GPU. Dùng **Theo đường cong**, **Cố định** hoặc trả quyền cho **BIOS**.
* Cài đặt giới hạn Min/Max PWM an toàn cho quạt.
* Nút **Test 100%** trong 5 giây để kiểm tra quạt tức thì.

### 6. 🌐 Đa ngôn ngữ & Tiện ích hệ thống
* Hỗ trợ **Tiếng Anh** và **Tiếng Việt**, rất mong đón nhận những bản dịch được đóng góp bởi các bạn!
* Chạy ngầm mượt mà tại **Khay hệ thống (System Tray)**.
* Kiểm tra cập nhật qua GitHub khi khởi động hoặc trong Cài đặt (cần Internet).
* Có thể bật **Khởi động cùng Windows** trong Cài đặt.

---

## 💻 Yêu cầu hệ thống
* **Hệ điều hành:** Windows 10 / Windows 11 (64-bit).
* **Quyền thực thi:** Chạy dưới quyền Quản trị viên (**Administrator**) để nạp driver điều khiển quạt.
* Bộ cài đã có .NET 8 và PawnIO Setup 2.2.0. Không cần SpeedFan.

---

## 📥 Cài đặt & Hướng dẫn sử dụng

### 1. Tải bộ cài đặt
* 👉 [**Tải xuống MI50FanControl_Setup.exe**](https://github.com/kingbone2006/MI50-Fan-Control/releases/latest/download/MI50FanControl_Setup.exe)

### 2. Cài đặt

1. Cần Windows x64, quyền quản trị, driver AMD có ADL, bo mạch có Super I/O được hỗ trợ và cổng PWM điều khiển độc lập. Kiểm tra dây quạt 4 chân và chọn chế độ PWM trong BIOS.
2. Nếu nâng cấp, sao lưu `%APPDATA%\MI50FanControl\appsettings.json`. Thoát bản cũ **từ khay hệ thống** và tắt các chương trình khác đang ghi PWM. Nút X có thể chỉ ẩn cửa sổ.
3. Chạy `MI50FanControl_Setup.exe`. Bộ cài đã có .NET 8 và PawnIO Setup 2.2.0, không cần Internet để cài. Nếu PawnIO chưa có hoặc dưới 2.0, bộ cài sẽ cài hoặc nâng cấp. Khởi động lại Windows nếu được yêu cầu. Không cần SpeedFan.

### 3. Hướng dẫn sử dụng

1. Mở **Cài đặt & Phần cứng**, kiểm tra tên GPU, bo mạch, chip Super I/O và nhiệt độ. Trong **Quản lý quạt**, chọn đúng cổng GPU, chọn **Cố định** hoặc **Theo đường cong**, rồi **Lưu**. Cấu hình cũ dựa trên số thứ tự quạt không được dùng để cấp quyền điều tốc.
2. Khi GPU không tải, thử **Test 100% (5 giây)**. Kiểm tra PWM đọc lại, RPM trước/sau và quan sát trực tiếp quạt GPU, CPU, case. Chỉ chạy tải khi đã xác nhận đúng quạt và nhiệt độ an toàn. Để trả quyền điều khiển, chọn **BIOS** rồi lưu hoặc thoát ứng dụng từ khay.

> **Không có cổng hợp lệ được chọn thì không có lệnh PWM**, kể cả Test và bảo vệ quá nhiệt. Tên `Fan #N` không đảm bảo trùng số in trên bo mạch. Phần mềm khóa cổng có tên chứa `CPU` hoặc `PUMP`, không thể nhận ra mọi đầu cắm tên chung. Các quạt chung hub, splitter hoặc kênh điện không thể điều khiển riêng.

### Khi quạt không phản ứng

Chạy `sc.exe query PawnIO` trong Terminal. Nếu trạng thái không phải `RUNNING`, kiểm tra cài đặt driver và khởi động lại nếu cần. Nếu PWM thay đổi nhưng RPM không tăng, kiểm tra cổng, nguồn, dây điều tốc, hub và BIOS. Không thử lần lượt các cổng chưa xác định. Xem [hướng dẫn kiểm tra](docs/TEST-VI.txt) và `%APPDATA%\MI50FanControl\Logs\app.log`.

[Báo lỗi](https://github.com/kingbone2006/MI50-Fan-Control/issues) kèm phiên bản, GPU, bo mạch, chip, tên cổng, chế độ BIOS và kết quả Test. Xóa thông tin cá nhân khỏi log trước khi gửi.

### Cập nhật và cài sạch

Mặc định OTA giữ cấu hình. Từ 4.0.5, chọn **Cài đặt sạch** nếu muốn xóa cả cấu hình, đường cong, nhật ký và bộ đếm ủng hộ. Sao lưu trước. Ứng dụng tải và kiểm tra bộ cài trước khi thoát. Khi xác nhận gỡ sạch trong Setup, bản cũ sẽ bị xóa trước khi mở giao diện cài mới. Không có hoàn tác nếu hủy sau đó. Chọn lại quạt GPU và thử khi không tải. OTA không mời khảo sát.

---

## 🗑️ Hướng dẫn gỡ cài đặt (Uninstallation Guide)

Gỡ ứng dụng qua Windows Settings → Apps; chọn gỡ sạch hoặc giữ dữ liệu. Sau khi gỡ thành công, bạn có thể chọn mở khảo sát Google Forms. PawnIO được giữ lại.

---

## ☕ Ủng hộ dự án (Donate)

Nếu bạn thích Project này và thấy nó hữu ích, bạn có thể ủng hộ và mời tôi 1 ly cà phê thông qua mã QR bên dưới:

<div align="center">

<img src="assets/donate_qr.jpg" alt="Mã QR Donate" width="280" style="border-radius: 12px; box-shadow: 0 4px 12px rgba(0,0,0,0.15);" />

<br/>

*Cảm ơn sự đồng hành và ủng hộ của các bạn! ❤️*

</div>

Ở lần thứ hai mở giao diện, ứng dụng mời bạn ủng hộ qua QR OCB (tiếng Việt) hoặc Ko-fi (tiếng Anh). Bạn cũng có thể tặng một sao miễn phí: vào **Cài đặt → Ủng hộ MI50 Fan Control**, xem hướng dẫn, mở [dự án](https://github.com/kingbone2006/MI50-Fan-Control), đăng nhập và bấm **Star** một lần. Khi thấy **Starred** là xong. Bạn có thể đóng ngay. Lời mời không lặp lại và không ảnh hưởng đến việc điều khiển quạt. Bộ đếm chỉ lưu trên máy, bắt đầu từ bản 4.0.4.

---

<br/>

# 🇬🇧 English

## 📖 Overview

MI50 Fan Control drives **one motherboard PWM header** from AMD GPU telemetry. It targets external cooling setups for Radeon Instinct MI50 and Radeon Pro VII, not onboard GPU fan controllers.

## ✨ Key Features

### 1. 🌡️ Real-Time AMD GPU Telemetry

* AMD ADL/PMLog provides GPU temperature and GPU and VRAM clock readings where available.

### 2. 🌀 Motherboard Fan Speed Control & Dynamic Chip Detection

* **v4.0.7** uses LibreHardwareMonitor and PawnIO. Hardware names come from the system, and only the selected GPU header receives PWM commands.

The counter tracks confirmed spinning RPM channels, not physical connectors. Show all headers in Fan Manager to inspect channels without RPM. The saved GPU header remains visible. A previously spinning GPU header with no rotation reported for at least 5 seconds at ≥30% requested PWM triggers a dashboard warning and log entry. No extra PWM writes are used for detection.

### 3. 📈 Intelligent Fan Curve Editor
* Multi-point temperature-to-speed curve mapping.
* Integrated **Smoothing** and **Hysteresis** algorithms to eliminate sudden fan noise oscillations during short-lived temperature spikes.

### 4. 🛡️ Emergency Overheat Protection

* At the configured temperature threshold (default 90°C), the app requests 100% PWM on the selected GPU header only.

### 5. 🎛️ Comprehensive Fan Manager

* Name your headers, set safe limits, choose Fixed or Curve and check RPM before and after a five-second test.

### 6. 🌐 Multilingual & System Utilities

* Vietnamese and English UI, tray controls, optional Windows startup and GitHub updates.

## 💻 System Requirements

Use Windows 10/11 x64, administrator rights, an AMD driver with ADL and a supported Super I/O with an independent PWM header. Check the motherboard manual and BIOS PWM mode.

## 📥 Download & Installation

* 👉 [**Download MI50FanControl_Setup.exe**](https://github.com/kingbone2006/MI50-Fan-Control/releases/latest/download/MI50FanControl_Setup.exe)

1
2. Confirm the monitored GPU and sensors in Settings. In Fan Manager select one verified GPU cooler header, choose Fixed or Curve and save. Legacy ordinal mappings are ignored. With no valid selection, neither Test nor emergency protection writes PWM.
3. At idle, run the five-second 100% test and physically verify which fan responds. CPU/PUMP name filters cannot identify generic headers. RPM indices can differ from PWM wiring. Shared splitters cannot be controlled independently. Do not load the GPU until cooling is verified.
4. Adjust the curve, smoothing, limits or manual override. The test and emergency mode (default threshold 90°C) request full duty regardless of normal limits. Select BIOS and save or exit via the tray to release control.

## 🗑️ Uninstallation Guide

Hardware support varies by board and firmware. Check `sc.exe query PawnIO` and `%APPDATA%\MI50FanControl\Logs\app.log` for diagnostics. Updates use GitHub Releases and require Internet access. Windows Apps offers removal with or without user data and an optional exit survey. PawnIO stays installed. OTA preserves settings by default. Clean install permanently removes settings and logs after confirmation, without a survey. Back up first and reselect your GPU fan afterwards.

---

## ☕ Support & Donate

If you enjoy this project and would like to support its ongoing development, feel free to buy me a coffee via Ko-fi:

<div align="center">

[![Buy Me A Coffee](https://img.shields.io/badge/Ko--fi-Buy%20Me%20A%20Coffee-FF5E5B?style=for-the-badge&logo=ko-fi&logoColor=white)](https://ko-fi.com/kingbone2006)

👉 **[https://ko-fi.com/kingbone2006](https://ko-fi.com/kingbone2006)**

<br/>

*Thank you so much for your generous support! ❤️*

</div>

A one-time, optional support invitation appears on the second visible opening. For a free way to help, open **Settings → Support MI50 Fan Control**, follow the illustrated guide, sign in to GitHub and click **Star** once. **Starred** means you’re done. Background starts do not count. The counter stays on your PC.

## Build / Biên dịch

Windows x64, .NET 8 SDK, PowerShell, `tar.exe`. Download the official [PawnIO Setup 2.2.0](https://github.com/namazso/PawnIO.Setup/releases/tag/2.2.0) separately for **building**; do not commit it. From the repository root:

```powershell
.\build.ps1 -PawnIO "$HOME\Downloads\PawnIO_setup.exe"
```

The script verifies the driver installer hash, runs simulated fan tests, publishes the app, packages modified LHM source, checks embedded files and produces `artifacts\MI50FanControl_Setup.exe`. Run the script before opening the full solution: Setup consumes the published app. First restore needs NuGet access; add `-Offline` if dependencies and Windows runtime packs are cached. No driver is installed by the build. See [release procedure](docs/PUBLISH.md).

## 📄 License & Acknowledgements / Giấy phép & Tri ân

Maintainer: **Vũ Quốc Hải (kingbone2006)** · [MIT](LICENSE) for project code. Thanks to [thinhmac1234-jpg and contributors](https://github.com/thinhmac1234-jpg/AMD-NVIDIA-FAN-CONTROLLER) for the PawnIO installer approach, and the LibreHardwareMonitor and PawnIO projects. Third-party components have [separate licenses](THIRD-PARTY-NOTICES.md).
