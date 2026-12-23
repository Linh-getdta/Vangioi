# Vạn Giới • 2.0
Game nhập vai 2D nhiều người do Unity 6000.7.1f1 và C# chạy. Đây là bản thử nghiệm dành cho nhóm bạn dùng mạng tin cậy.

## Chơi cùng nhau

1. Trên máy Windows, giải nén toàn bộ gói vào một thư mục. Chạy **May-chu.cmd** một lần rồi mở **VanGioi.exe**. Nếu máy chủ đang chạy thì chỉ mở game. Nhật ký máy chủ ở realm.log trong thư mục chạy. Máy chủ dùng UDP 7777 và tối đa 50 kết nối.
2. Trên máy chạy máy chủ, nhập 127.0.0.1. Trên máy khác hoặc Android dùng chung Wi-Fi, nhập IPv4 của máy chủ. Khi build, máy này dùng 192.168.1.27. IP có thể thay đổi. Có thể dùng ipconfig để kiểm tra địa chỉ Wi-Fi. Đừng dùng địa chỉ 127.0.0.1 trên điện thoại.
3. Android 8 trở lên, CPU ARM64, xoay ngang. Cài VanGioi.apk rồi bấm Khởi hành. Chọn một trong ba ô nhân vật, tên, ngoại hình và đường tu. Từng ô gắn với dữ liệu ứng dụng trên thiết bị đó. Đổi màu áo trong túi đồ. Đừng xóa dữ liệu ứng dụng nếu muốn giữ quyền vào nhân vật.
4. Nếu chưa vào được, kiểm tra địa chỉ, kết nối Wi-Fi riêng, chế độ cô lập thiết bị hoặc quyền kết nối của ứng dụng trên mạng riêng. Không có máy chủ Internet công cộng hay tài khoản khôi phục. Không chuyển tiếp cổng này ra Internet. Khi muốn dừng, cho mọi người thoát qua Cài đặt, chờ lưu rồi kết thúc tiến trình máy chủ. Máy chủ lưu tại thư mục LocalLow/Thanh Van/Van Gioi/Realm2 trong AppData của tài khoản Windows.

## Từ phàm nhân đến khai tông

- Bắt đầu tại Vân Lai Trấn. Đến gần Mộc Lan và bấm **Gặp Mộc Lan** để nhận việc. Nút **Chỉ đường** đưa bạn đến đích. Cần bấm tương tác khi đến cửa phó bản. Bản đồ nhỏ mở các điểm đến và Hồi thành.
- Ra ngoài vòng bảo hộ để đánh yêu thú. Giữ đánh để tự chọn địch gần nhất. Nhặt yêu đan, linh thạch, linh thảo và trang bị tự động. Vào **Túi đồ** để mặc giáp, cầm kiếm, đổi màu áo hoặc luyện một viên Hồi Xuân Đan từ ba linh thảo. Giáp và kiếm giữ phẩm cao nhất đã săn. Đổi trang bị sau 5 giây rời giao tranh.
- **Tu luyện** mở động phủ. Tu Đạo dùng linh lực và hai thần thông. Tu Tiên dùng tiên lực và hai tiên thuật. Tu Cổ gồm Cổ Thần, Cổ Yêu và Cổ Ma, thiên về nhục thân. Đến Tinh Nhãn phía tây bắc để hấp thu năng lượng hành tinh. Sau phó bản thứ hai, Cổ tộc nhận Cổ ấn tăng 30% sức đánh.
- Bấm **Nhập định** và giữ kết nối để tích lũy tu vi. Di chuyển hoặc trúng đòn sẽ dừng. Tu Đạo và Tu Tiên nhận 2 tu vi/giây, Cổ tộc nhận 5 tại Tinh Nhãn. Android có thể tạm ngưng game khi khóa màn hình. Đột phá cần đủ tu vi, yêu đan và 50 điểm năng lượng. Tối đa 18 bậc.
- Hạ Xích Giác Vương ở Băng Nguyệt Cốc rồi về báo công để mở chiêu đầu. Sau đó nhận việc ở Điện U Minh. Ba đòn trực diện của boss đủ hạ nhân vật đầy máu nếu không đỡ, né hay hồi máu. Vòng đỏ báo vùng sắp bị đánh. Người cùng đánh boss ở gần cũng được nhận thưởng.
- Người chơi ở ngoài vùng bảo hộ có thể tấn công nhau. Người thắng đoạt một phần linh thạch, tối đa một yêu đan và hồn lực. Hấp thu hồn lực từ boss hoặc đối thủ qua Túi đồ. Người chết tạm mất 15% tu vi chưa tiêu, làm tròn xuống. Gặp Mộc Lan, nhận việc hồi hồn, hạ hai yêu thú rồi trở về gặp bà để nhận lại phần đã mất.
- Tại quán trọ, nhập tên tông đã có để gia nhập. Tên mới sẽ lập tông với 30 linh thạch. Đồng môn không gây sát thương cho nhau.

## Điều khiển
Cần ảo bên trái, cụm chiêu bên phải. Trên PC dùng WASD, J đánh, Space né, K đỡ, U/I tung chiêu, H uống đan, F tương tác, B túi đồ, C tu luyện, Q bản đồ. Bấm Cài đặt để đổi mười phím thao tác, Esc đóng bảng.

## Mã nguồn
Mở thư mục VanGioi bằng Unity 6000.7.1f1. Scene chính ở Assets/Scenes/VanGioi.unity. Trong Editor dùng Play làm client. Chạy Windows player với `-batchmode -nographics --realm-server -logFile realm.log` để làm máy chủ. Dùng menu Vạn Giới trong Editor ở bản Android, build từ đường dẫn ASCII để tránh lỗi Gradle. Chạy VerifyRealm.Test() trong Editor để kiểm tra logic.

Claude trên máy đã hỗ trợ công thức cân bằng và tên chiêu. Codex triển khai máy chủ, cơ chế chơi, giao diện, hình ảnh, đóng gói và kiểm thử. Hình minh họa và hoạt ảnh 2D là tài nguyên gốc của dự án. Mỗi bộ áo dùng phối màu và hiệu ứng trang trí trên cùng bộ hoạt ảnh của nhân vật. Cốt truyện ngắn và nhân vật là sáng tác riêng.
