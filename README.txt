SCREEN BRIDGE 0.3.0 — WINDOWS

CÀI MỘT LẦN
Đóng Screen Bridge cũ. Giải nén đầy đủ ZIP, bấm Install.cmd.
Cài trong %LOCALAPPDATA%\CustomerScreenBridge; shortcut Screen Bridge ngoài Desktop.
Không cần admin, không thay đổi PowerShell execution policy.

KÍCH HOẠT KÊNH CẬP NHẬT (một lần)
Tạo repository PUBLIC tên screen-bridge thuộc tài khoản tdwoodart-hue tại https://github.com/new. Có thể tạo README.
Bấm Publish-initial.cmd và xác nhận Y. Git có thể yêu cầu đăng nhập GitHub hoặc cấu hình danh tính commit.
Chỉ các file chương trình được publish, không có dữ liệu khách, mật khẩu hoặc cấu hình cá nhân.
Nếu đã có update.txt hoặc ScreenBridge.cs, script từ chối ghi đè.

TỰ CẬP NHẬT
Mỗi lần mở bằng shortcut, launcher đọc update.txt từ địa chỉ GitHub cố định qua HTTPS.
Chỉ tải bản có số phiên bản cao hơn, kiểm tra SHA256 source, biên dịch vào thư mục riêng và kiểm tra phiên bản assembly.
Chỉ chuyển current.txt sau khi form mới gửi tín hiệu đã mở. Nếu tải/biên dịch/khởi động thất bại, giữ và chạy bản đang cài.
Không cập nhật khi app đang mở; đóng và mở lại để cập nhật. Không tự đóng app trong khi soạn tin.
Log ở %LOCALAPPDATA%\CustomerScreenBridge\update.log, không ghi nội dung hội thoại.
Kênh này chưa dùng chữ ký số độc lập: SHA256 phát hiện sai lệch với manifest, không bảo vệ khỏi tài khoản GitHub bị chiếm. Chỉ cấp quyền ghi repo cho người tin cậy. Không chỉnh manifest/nguồn bằng tay trừ khi phát hành có kiểm tra.

PHÁT HÀNH BẢN SAU
Sửa ScreenBridge.cs, tăng AssemblyVersion và tiêu đề; tính SHA256 chính xác trên bytes của file. Commit ScreenBridge.cs và update.txt (dạng a.b.c.d|sha256) cùng một lần lên main. Không thay đổi encoding/line endings sau khi tính hash. Giữ .gitattributes.
Launcher không tự thay thế chính nó; nếu cần sửa launcher, phải phát hành bộ cài mới riêng.

TÙY CHỌN KHỞI ĐỘNG WINDOWS
Có thể chạy từ Run (Win+R):
"%LOCALAPPDATA%\CustomerScreenBridge\ScreenBridgeLauncher.exe" --startup-on
Tắt: dùng --startup-off. Mặc định tắt.

SỬ DỤNG
Giữ cơ chế v0.2: chọn vùng chat một lần, Ctrl+Alt+1 chụp lại, Ctrl+Alt+2 dán câu trả lời đã copy khi đang focus đúng ô chat; kiểm tra đúng khách rồi tự gửi.
Chỉ lưu thương hiệu đã chọn. Không lưu hội thoại, không tự gửi và chưa kết nối tự động với ChatGPT.

KIỂM THỬ
Kiểm tra hash, cấu trúc gói và mã nguồn đã thực hiện; chưa chạy trên Windows thật. Thử bằng hội thoại mô phỏng trước. Kênh cập nhật chưa hoạt động cho tới khi repo được tạo và publish thành công.


0.4.0 — Gói ChatGPT và kiến thức shop
Chọn vùng bao gồm tên khách và nội dung tin nhắn, tránh ô nhập và nội dung không liên quan. Chụp lần đầu hoặc Ctrl+Alt+1 sẽ copy ảnh gộp cùng hướng dẫn và kiến thức thương hiệu. Dán vào ChatGPT thường, xem ảnh và tự gửi yêu cầu. Copy đúng câu trả lời, quay lại ô nhập đúng khách, Ctrl+Alt+2. Không tự gửi khách. Có thể sửa kiến thức shop (tối đa 1800 ký tự) riêng từng thương hiệu; lưu local, không đưa lên repo. Giá và chính sách mặc định không có số tiền cố định. Theo dõi vùng thay đổi chỉ dựa trên hình ảnh, xóa bản nháp khi thay đổi ổn định. Không xác minh tuyệt đối danh tính khách, không tự phân loại tin mới hoặc kết nối API AI. Khả năng nhận ảnh gộp, phím tắt và thao tác Windows cần kiểm thử thực tế.

0.5.0 — Chuyển cửa sổ bằng phím tắt
Mở ChatGPT và Meta ở hai cửa sổ riêng. Ctrl+Alt+3 khi ChatGPT ở trước, xác nhận tên cửa sổ. Chỉ nhớ trong phiên chạy. Chọn vùng hội thoại ban đầu như cũ. Ctrl+Alt+1 khi Meta ở trước: chụp lại, copy gói và yêu cầu Windows chuyển sang ChatGPT. Người dùng kiểm tra cửa sổ, Ctrl+V và tự gửi cho AI. Copy phản hồi, Ctrl+Alt+4 để về cửa sổ khách; kiểm tra khách, bấm ô nhập, Ctrl+Alt+2 để dán. Không tự gửi. Nếu Windows chặn chuyển focus, dùng Alt+Tab. Chưa kiểm thử trên Windows thật.

0.5.1 — Khắc phục phím tắt không phản hồi
Đăng ký từng phím riêng, hiện thông báo nếu phím bị chiếm. Khi ở cửa sổ khách, Ctrl+Alt+1 chụp lại vùng nếu hợp lệ; nếu chưa có vùng hoặc vùng cũ không hợp lệ, mở màn hình chọn vùng ngay. Nếu không thể chuyển cửa sổ AI, hiện lý do và giữ gói trong clipboard. Không tự gửi. Chưa kiểm thử Windows thật.

0.6.0 — Kiểm thử offline, quy tắc bán hàng và thư viện ảnh
Nút Kiểm thử mở cửa sổ khách giả lập riêng, không có kết nối Meta. Chọn tình huống, Ctrl+Alt+1, kéo vùng tên khách và nội dung (không lấy ô nhập/nút). Bấm Copy mẫu test, focus ô nhập, Ctrl+Alt+2. Gửi giả lập chỉ thay đổi nội dung tại máy. Đổi khách trước khi dán để kiểm tra chặn vùng thay đổi. Tự kiểm tra chạy 10 ca bộ lọc. Có thể dán gói ảnh sang ChatGPT thủ công để đánh giá AI. Ảnh bảng giá lưu PNG local theo thương hiệu, copy rồi dán tay; không gửi tự động. AI được hướng dẫn dùng [BANG_GIA] ở dòng cuối nếu cần kèm ảnh; app bỏ mã và nhắc đính kèm. Chặn KHÔNG CẦN TRẢ LỜI và CẦN CHỦ SHOP. Chưa biên dịch hoặc kiểm thử Windows thật.

0.7.0 — Workspace hai cột, trạng thái, nút khởi động lại gọi launcher sau khi app thoát, mẫu trả lời nhanh và copy bảng giá nhanh. Xem AGENTS.md để biết quy trình kiểm thử và phát hành. Bản ứng viên cần qua Windows CI trước khi đưa lên main.

0.7.1 — Vá lỗi cập nhật: launcher đọc commit main qua GitHub API, tải manifest/source theo commit, kiểm SHA256, thử lại và hiện lỗi khi giữ bản cũ. Nút Khởi động lại từ app 0.7.1 nâng cấp launcher đã cài một lần, có backup. Sau khi lên 0.7.1, bấm Khởi động lại để hoàn tất migration. Trạng thái cần kèm bảng giá tồn tại trong phiên khi lấy phản hồi/mẫu; xóa khi đổi hội thoại hoặc thương hiệu. Không tự gửi. Kiểm tra thực tế trên Windows trước khi tuyên bố ổn định.

0.8.0 — Nhận phản hồi vào phiên hiện tại bằng Ctrl+Alt+4 từ cửa sổ ChatGPT, dán bằng Ctrl+Alt+2, Ctrl+Alt+5 copy ảnh bảng giá nếu phù hợp và vùng hội thoại chưa đổi. Bản nháp đã nhận không bị thay bởi clipboard mới. Chế độ khách giả lập nhận mẫu trực tiếp. Không tự gửi; không tự xác minh tuyệt đối danh tính hoặc ô nhập. Launcher giữ 0.7.1.

0.9.0 — Học mẫu đã duyệt: Học mẫu trả lời > Lấy bản nháp (hoặc tự nhập) > chỉnh bỏ dữ liệu riêng > Thêm mẫu > Lưu thay đổi. Quản lý riêng theo thương hiệu, tối đa 12 mẫu. Mẫu được đưa vào phần tham khảo văn phong của gói AI tiếp theo, không tự lưu hội thoại hay huấn luyện mô hình. Có thể sửa/xóa mẫu. Không cần thay launcher 0.7.1.
