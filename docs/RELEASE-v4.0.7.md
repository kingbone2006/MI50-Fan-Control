MI50 Fan Control v4.0.7 — Windows x64

• Bộ đếm chỉ tính kênh có RPM đang quay đã xác nhận. Ẩn kênh chưa có tín hiệu theo mặc định, không đánh lại số cổng. Bật Hiện cả các cổng chưa có tín hiệu RPM trong Quản lý quạt nếu cần.
• Luôn giữ cổng GPU đã chọn trên Dashboard. Phân biệt dừng quay với mất dữ liệu. Cảnh báo nếu quạt GPU từng quay trong phiên mất RPM ít nhất 5 giây khi PWM yêu cầu từ 30%.
• Không ghi PWM để dò quạt. Sau nâng cấp hãy xác minh cổng và thử khi GPU không tải.

English: Count confirmed spinning RPM channels rather than all PWM controls. Show unconfirmed headers in Fan Manager. The selected GPU header stays visible. A dashboard warning and log entry flag a sustained loss of rotation after confirmation. No renumbering or active PWM probing.
