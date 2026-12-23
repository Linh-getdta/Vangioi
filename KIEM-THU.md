# Kết quả kiểm thử Vạn Giới 2.0

## Phạm vi đã chơi

- Máy chủ Unity chạy độc lập trên Windows, không đồ họa. Đã kết nối đồng thời một client Windows chạy nền và một client trong Editor. Lần đầu vào có hồ sơ và ảnh chụp trạng thái. Số người online tăng từ một lên hai rồi giảm khi thoát.
- Đã kết nối bằng địa chỉ loopback và IPv4 Wi-Fi 192.168.1.27 từ chính máy chủ. Test đi từ quán Vân Lai theo nhiệm vụ vào Băng Nguyệt Cốc, gặp boss, đỡ đòn, né, uống đan, chết, hồi sinh rồi nhận nhiệm vụ hồi hồn. Đã kiểm tra lại khoảng cách dừng trước boss và lớp hiển thị nhân vật.
- Đã thử nhân vật Tu Tiên nhận nhiệm vụ, rời máy chủ, kết nối lại cùng hồ sơ và rời lần nữa. Nhiệm vụ vẫn ở trạng thái đã nhận, máu 180, Unity không báo lỗi hoặc cảnh báo trong lượt này.
- VerifyRealm.Test trong Assets/Editor/VerifyRealm.cs đã xác nhận giới hạn 50, từ chối người 51, điều kiện khoảng cách NPC, vị trí hấp thu cổ tộc, 3 đòn boss, mất và khôi phục tu vi đúng một lần, nhặt và mặc đồ, đột phá, cổng nhiệm vụ, học chiêu, hấp thu, né, đoạt vật phẩm trong PvP và tông môn.
- Một bài mô phỏng CPU trong Editor tạo 50 nhân vật. Trong 600 nhịp, mỗi nhân vật thay đổi hướng đi, tấn công và né. Kiểm tra 15.000 trạng thái về giới hạn máu và vị trí, mất khoảng 87 ms trên máy build. Số này chỉ đo vòng mô phỏng và đóng gói trạng thái đơn lẻ, chưa tính truyền mạng, kết xuất đồ họa hay 50 điện thoại thật.

## Kết nối

Máy chủ quyết định chiến đấu và lưu hồ sơ. Client gửi cần điều khiển và yêu cầu hành động, nội suy vị trí hiển thị. Không dự đoán kết quả sát thương. Mỗi snapshot chứa tối đa 24 đối tượng bao gồm chính người chơi trong cùng khu vực, mỗi đối tượng 28 byte. Với 10 lượt gửi mỗi giây, riêng phần đối tượng tối đa 6.720 byte/giây/client, chưa tính tiêu đề gói, tên, hồ sơ và gửi lại. Mô phỏng 20 nhịp/giây. Thông số và căn cứ trong [NETWORKING.md](NETWORKING.md).

Hồ sơ ở máy chủ. Mỗi thiết bị có 3 mã vào nhân vật lưu bằng PlayerPrefs. Khi đổi thiết bị hoặc xóa dữ liệu ứng dụng, mã này có thể mất. Nếu tắt máy chủ, tất cả client mất kết nối, có thể vào lại khi mở máy chủ. Không tự chuyển quyền host. Một tiến trình dùng một thư mục lưu. Không có tài khoản Internet, mã hóa kênh, dịch vụ đám mây hoặc máy chủ Internet công cộng. Chỉ dùng trong nhóm tin cậy. Chưa đo mạng di động và chưa chạy trên điện thoại thật.

## Bản dựng

Đồ họa 2D và các bộ trang phục dùng chung hoạt ảnh trên từng nhân vật. Giáp và kiếm được biểu diễn bằng biểu tượng. Lời dẫn truyện gồm ba cảnh minh họa có chuyển động và phụ đề. Tính năng hiện có là một bản chơi thử gồm ba vùng, hai phó bản, chưa phải một game thương mại hoàn chỉnh.
