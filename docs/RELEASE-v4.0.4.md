MI50 Fan Control v4.0.4 — PawnIO | Windows x64

Tải MI50FanControl_Setup.exe. Bộ cài offline đã có .NET 8 và PawnIO Setup 2.2.0. Không cần cài SpeedFan. Khởi động lại nếu Windows yêu cầu.

Mới ở v4.0.4: Lần đầu mở ứng dụng, bạn có thể trải nghiệm ngay. Lần thứ hai mở giao diện, bạn sẽ thấy một lời mời ủng hộ duy nhất qua QR OCB hoặc Ko-fi, tùy ngôn ngữ. Có thể đóng ngay và tiếp tục sử dụng mọi tính năng. Chạy nền không tính là mở giao diện. Không thay đổi thuật toán điều tốc.

Điểm mới trong dòng 4.0:
- Điều khiển một cổng PWM đã lưu thay vì áp dụng cho mọi quạt. Chế độ đường cong, cố định, ghi đè thủ công, Test và bảo vệ nhiệt cùng dùng cổng này.
- Chuyển sang LibreHardwareMonitor và PawnIO. Bổ sung xử lý PWM 8-bit cho ITE IT8772E. Test 100% trong 5 giây hiển thị PWM đọc lại và RPM trước/sau.
- Sửa lỗi khởi động WPF và mở lại ứng dụng từ khay hệ thống.
- v4.0.3: lấy tên GPU, bo mạch và chip Super I/O từ hệ thống. Không dùng tên model mẫu nếu không nhận diện được.

Khi nâng cấp: thoát bản cũ từ khay hệ thống. Kiểm tra lại cổng quạt GPU trong Quản lý quạt và bấm Lưu. Cấu hình cũ theo số thứ tự không được tự động áp dụng. Chưa chọn cổng hợp lệ thì Test và bảo vệ quá nhiệt không điều tốc. Thử khi GPU không tải; kiểm tra đúng quạt trước khi chạy tải. Khả năng điều khiển tùy bo mạch, BIOS và dây nối.

English — Version 4.0.4 adds a one-time optional support invitation on the second visible opening. No changes to fan control. Run MI50FanControl_Setup.exe (offline, .NET 8 and PawnIO included). The 4.0 series replaces SpeedFan, restricts PWM to one saved GPU header, adds IT8772E handling and test feedback, and fixes startup/tray issues. Version 4.0.3 reports detected hardware names instead of assumed models. Exit the old version, verify and save the correct header, then test at idle. No valid selection means no PWM writes, including emergency mode. Board support varies.

Thanks to thinhmac1234-jpg and contributors, LibreHardwareMonitor and PawnIO.
