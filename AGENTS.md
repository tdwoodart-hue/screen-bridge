# Screen Bridge — quy tắc phát triển và bàn giao

## Mục tiêu
Trợ lý Windows cho The Luvin và Doikhung. Giảm thao tác chụp, gửi AI, soạn và dán phản hồi; không tự gửi khách. Không cần khách thật để kiểm thử.

## Quy tắc bắt buộc mỗi lần thay đổi
1. Đọc mã hiện tại, README.txt và file này; giữ tương thích .NET Framework 4.x / csc.exe cũ.
2. Phát triển trên nhánh riêng. Tăng AssemblyVersion, tiêu đề và update.txt đồng bộ; SHA256 tính trên bytes chính xác, giữ BOM và line endings.
3. Chạy GitHub Actions Windows: compile app + launcher, xác minh manifest, chạy bộ lọc phản hồi. Kiểm tra kết quả thật, không ghi PASS khi chưa chạy.
4. Kiểm thử bằng khách giả lập, không lấy khách thật: quảng cáo, hỏi giá, size riêng, đã báo giá, cảm ơn, phí ship, đổi khách giữa lúc AI trả lời, clipboard sai, bảng giá thiếu, phím tắt bị chiếm, khởi động lại.
5. Không phát hành lên main nếu build/test thất bại hoặc chưa xác minh; ghi rõ phần chưa kiểm thử thực tế. Kiểm tra thủ công GUI, focus, clipboard và restart trên Windows trước khi tuyên bố ổn định.
6. Không push Vercel cho dự án Windows này. Không đưa dữ liệu khách, ảnh riêng, token, mật khẩu hoặc hồ sơ local lên repo công khai.

## Quy trình bán hàng Doikhung
- Dùng cách gọi Doikhung, xưng shop/bạn, ngắn gọn tự nhiên.
- Khách gửi quảng cáo hoặc hỏi giá: chủ động báo giá, tặng 5 nam châm mỗi bảng, hỏi kích thước; kèm ảnh bảng giá đã xác nhận. Không hỏi lại khách có quan tâm không.
- Nếu đã báo giá hoặc khách cảm ơn/hẹn lại, KHÔNG CẦN TRẢ LỜI. Nếu thiếu dữ liệu, hỏi khách hoặc chủ shop, không bịa.
- [BANG_GIA] là chỉ dẫn nội bộ; tuyệt đối không dán vào khách. CẦN CHỦ SHOP cũng không dán.
- Chỉ lưu cấu hình thương hiệu, bảng giá và kiến thức shop tại máy. Không tự gửi tin nhắn.

## Phím tắt
Ctrl+Alt+1 chụp/chuyển AI; Ctrl+Alt+2 dán sau khi kiểm tra; Ctrl+Alt+3 đăng ký cửa sổ AI riêng; Ctrl+Alt+4 quay về khách. Nếu Windows chặn focus, chuyển tay. Luôn kiểm tra đúng hội thoại.

## Cập nhật
Launcher tải manifest và nguồn, kiểm SHA256, biên dịch, xác nhận app mở rồi mới đổi current.txt; giữ bản cũ nếu lỗi. Nút Khởi động lại gọi launcher sau khi tiến trình app thoát. Không sửa launcher nếu không cần. Nhật ký: %LOCALAPPDATA%\CustomerScreenBridge\update.log.

## Bàn giao
Ghi phiên bản, commit/PR, test đã chạy và kết quả, lỗi/chưa test, thao tác tối thiểu để người dùng tiếp tục. Ưu tiên tự kiểm thử, không yêu cầu khách thật.

## Đánh số phiên bản (SemVer)
- MAJOR.MINOR.PATCH: PATCH cho sửa lỗi/hiệu chỉnh tương thích; MINOR cho một nhóm tính năng mới tương thích; MAJOR cho thay đổi không tương thích. Với 0.x, chưa cam kết ổn định API; 1.0.0 chỉ khi đạt tiêu chí ổn định đã thống nhất. Không tăng version theo từng commit. AssemblyVersion và update.txt dùng MAJOR.MINOR.PATCH.0; giao diện dùng 3 số. Không giảm số phiên bản đã phát hành.
- Bản 0.7.1 sửa launcher: lấy SHA nhánh main qua GitHub API, tải manifest và source theo cùng SHA, kiểm hash, thử lại tối đa 3 lần, báo lỗi và giữ phiên bản cũ. App nhúng đúng nguồn launcher đã kiểm thử; nút Khởi động lại biên dịch và thay launcher cũ có backup. Chỉ đổi launcher khi version thấp hơn. Không ghi dữ liệu shop.

## Nhận phản hồi v0.8.0
Ctrl+Alt+4 từ cửa sổ AI đã đăng ký: nhận văn bản clipboard mới vào phiên hội thoại hiện tại rồi quay về khách. Ctrl+Alt+2 dán nội dung đã nhận nếu cửa sổ/vùng ảnh vẫn hợp lệ; khi bản nháp đã chỉnh, dùng nút dán trong app. Ctrl+Alt+5 copy ảnh bảng giá khi phản hồi đã dán và vùng chưa đổi, người dùng Ctrl+V rồi tự gửi. Nếu gửi văn bản trước hoặc nội dung vùng đổi, dùng thư viện ảnh thủ công. Không tự gửi hoặc tự lấy nội dung cửa sổ AI. Sandbox có thể nhận mẫu và kiểm tra chặn nội bộ mà không cần AI.

## Mẫu phong cách v0.9.0
Chỉ lưu mẫu dùng chung do chủ shop chủ động duyệt. Nút Học mẫu trả lời cho phép lấy bản nháp, chỉnh bỏ tên/địa chỉ/mã đơn/thông tin riêng, thêm/sửa/xóa, rồi xác nhận lưu. Tối đa 12 mẫu mỗi thương hiệu, 300 ký tự/mẫu. Bộ lọc email/điện thoại/liên kết chỉ hỗ trợ, không bảo đảm ẩn danh. Mẫu local nhưng sẽ được đưa vào gói ChatGPT khi người dùng gửi ảnh. Chỉ dùng làm ví dụ văn phong, không thay quy tắc giá/chính sách hiện hành. Không huấn luyện mô hình hoặc tự thu thập lịch sử khách. Kiểm tra cô lập thương hiệu, xóa, dữ liệu lỗi, giới hạn prompt và thao tác lưu.

## Auto Pilot (phiên bản độc lập)
Dùng Chrome Native Messaging host vn.screenbridge.autopilot, chỉ origin extension jicnihpeljnfoclifbhoeecocalojmpf. Cài thư mục ổn định %LOCALAPPDATA%/CustomerScreenBridge/AutoPilot/extension một lần. Host lấy commit main qua API, tải pilot/release.json và 3 tệp cố định theo SHA, kiểm hash và quyền manifest; giữ backup và báo lỗi. Không tự cập nhật host. Chrome alarm 5 phút, tạm dừng trong bài thử, reload khi version trên đĩa mới hơn. Chỉ khách giả lập; không truy cập Meta. Kiểm thử Windows và JS trước merge; chưa coi bài AI thật hoặc native reload thật là PASS khi chưa chạy. Tăng version pilot độc lập; cập nhật đủ hash release.json; không đổi key hoặc quyền mà không có duyệt cài đặt mới.

Auto Pilot 0.1.3: ảnh thực tế 28/11 xác nhận tìm và nhập ô ChatGPT thành công, nhưng dừng trước gửi vì so khớp xuống dòng. Dùng prompt một dòng, chuẩn hóa khoảng trắng/NFC, chờ editor cập nhật, vẫn kiểm tra nội dung trước gửi. Chỉ khách giả lập. Không coi test logic là AI thật đã thành công.
