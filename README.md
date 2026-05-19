# Web Shop - Website bán hàng thời trang

Web Shop là ứng dụng web bán hàng thời trang được xây dựng bằng ASP.NET MVC 5, Entity Framework và SQL Server. Dự án mô phỏng đầy đủ các nghiệp vụ cơ bản của một cửa hàng trực tuyến: xem sản phẩm, tìm kiếm, lọc, giỏ hàng, đặt hàng, đánh giá sản phẩm, quản lý đơn hàng, quản lý tồn kho, khuyến mãi và hỗ trợ khách hàng.

![ASP.NET MVC](https://img.shields.io/badge/ASP.NET%20MVC-5.2.9-blue)
![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.7.2-purple)
![Entity Framework](https://img.shields.io/badge/Entity%20Framework-5.0.0-green)
![SQL Server](https://img.shields.io/badge/Database-SQL%20Server-red)

## Tổng quan

Dự án được chia thành các khu vực theo vai trò người dùng:

- Khách hàng: xem danh sách sản phẩm, xem chi tiết, lọc theo danh mục/thương hiệu/giá, thêm vào giỏ hàng, đặt hàng, quản lý tài khoản, theo dõi đơn hàng và gửi tin nhắn hỗ trợ.
- Nhân viên: tiếp nhận và xử lý đơn hàng, quản lý tồn kho, hỗ trợ khách hàng và lập báo cáo.
- Quản trị viên: quản lý sản phẩm, danh mục, thương hiệu, khuyến mãi, nhân viên, tài khoản, đơn hàng, tồn kho và báo cáo thống kê.

## Tính năng chính

### Khách hàng

- Đăng ký, đăng nhập và đổi mật khẩu.
- Xem danh sách sản phẩm có phân trang.
- Tìm kiếm sản phẩm theo từ khóa.
- Lọc sản phẩm theo danh mục, thương hiệu và khoảng giá.
- Sắp xếp sản phẩm theo giá tăng/giảm và tên A-Z.
- Xem chi tiết sản phẩm, hình ảnh, size, màu sắc, tồn kho và sản phẩm liên quan.
- Thêm sản phẩm vào giỏ hàng theo size, màu sắc và số lượng.
- Cập nhật, xóa từng sản phẩm hoặc xóa toàn bộ giỏ hàng.
- Đặt hàng, chọn phương thức thanh toán và địa chỉ giao hàng.
- Xem lịch sử đơn hàng và chi tiết đơn hàng.
- Đánh giá sản phẩm bằng điểm sao, nội dung và hình ảnh.
- Gửi tin nhắn hỗ trợ đến nhân viên.

### Quản trị viên

- Dashboard tổng quan về sản phẩm, đơn hàng, khách hàng, doanh thu và tồn kho thấp.
- Quản lý sản phẩm: thêm, sửa, xóa, tìm kiếm, lọc, phân trang và upload hình ảnh.
- Quản lý danh mục, thương hiệu, size, màu sắc và khuyến mãi.
- Quản lý đơn hàng và cập nhật trạng thái xử lý.
- Quản lý tồn kho theo sản phẩm, size và màu sắc.
- Quản lý nhân viên và tài khoản.
- Xem, tải về và xóa báo cáo do nhân viên tạo.

### Nhân viên

- Theo dõi và xử lý đơn hàng.
- Quản lý tồn kho và cập nhật số lượng tồn.
- Phản hồi tin nhắn hỗ trợ của khách hàng.
- Tạo báo cáo tồn kho/gửi báo cáo cho quản trị viên.

## Công nghệ sử dụng

- ASP.NET MVC 5.2.9
- .NET Framework 4.7.2
- Entity Framework 5.0.0
- SQL Server / SQL Server Express
- Razor View Engine
- Bootstrap 5.2.3
- jQuery 3.7.0
- jQuery Validation 1.19.5
- Newtonsoft.Json 13.0.3

## Cấu trúc thư mục

```text
Web_Shop/
├── App_Start/              # Cấu hình route, filter, bundle
├── Content/                # CSS, Bootstrap, hình ảnh banner/sản phẩm/chi tiết
├── Controllers/            # Controller cho Home, Cart, User, Admin, Staff
├── Models/                 # ViewModel cho dashboard, giỏ hàng, đơn hàng, admin
├── Scripts/                # Thư viện JavaScript
├── Uploads/                # File báo cáo và tệp upload
├── Views/                  # Razor views theo từng khu vực chức năng
├── Model1.edmx             # Entity Framework Database First model
├── Web.config              # Cấu hình ứng dụng và connection string
├── Web_Shop.csproj         # File project ASP.NET MVC
└── Web_Shop.sln            # Visual Studio solution
```

## Yêu cầu môi trường

- Windows
- Visual Studio 2019/2022 hoặc mới hơn
- .NET Framework 4.7.2 Developer Pack
- SQL Server hoặc SQL Server Express
- NuGet Package Restore được bật trong Visual Studio

## Hướng dẫn cài đặt

1. Clone repository:

   ```bash
   git clone <repository-url>
   cd Web_Shop
   ```

2. Mở file solution bằng Visual Studio:

   ```text
   Web_Shop.sln
   ```

3. Restore các gói NuGet:

   - Visual Studio thường tự restore khi build.
   - Hoặc chọn `Tools > NuGet Package Manager > Manage NuGet Packages for Solution`.

4. Cấu hình SQL Server và connection string trong `Web.config`.

5. Build solution:

   ```text
   Build > Build Solution
   ```

6. Chạy ứng dụng bằng IIS Express:

   ```text
   Debug > Start Debugging
   ```

## Cấu hình cơ sở dữ liệu

Ứng dụng sử dụng Entity Framework Database First với connection string tên `QL_ThoiTrangEntities` trong `Web.config`.

Ví dụ connection string mẫu:

```xml
<add name="QL_ThoiTrangEntities"
     connectionString="metadata=res://*/Model1.csdl|res://*/Model1.ssdl|res://*/Model1.msl;provider=System.Data.SqlClient;provider connection string=&quot;data source=YOUR_SERVER;initial catalog=QL_ThoiTrang;user id=YOUR_USER;password=YOUR_PASSWORD;trustservercertificate=True;MultipleActiveResultSets=True;App=EntityFramework&quot;"
     providerName="System.Data.EntityClient" />
```

Khi chạy trên máy khác, cần cập nhật:

- `data source`: tên SQL Server instance.
- `initial catalog`: tên database, mặc định là `QL_ThoiTrang`.
- `user id` và `password`: tài khoản SQL Server phù hợp.
- Nếu dùng Windows Authentication, cần điều chỉnh provider connection string tương ứng.

> Lưu ý: Không nên commit mật khẩu thật lên GitHub. Khi public repository, hãy thay connection string bằng cấu hình mẫu hoặc dùng biến môi trường trong môi trường triển khai.

## Phân quyền

Hệ thống sử dụng session để kiểm tra trạng thái đăng nhập và vai trò:

- `Session["User"]`: khách hàng đã đăng nhập.
- `Session["Admin"]`: quản trị viên đã đăng nhập.
- Khu vực Staff có luồng xử lý riêng cho nhân viên.

Các action quan trọng đều kiểm tra session trước khi cho phép truy cập vào trang quản lý, giỏ hàng, thanh toán hoặc hỗ trợ.

## Một số màn hình chức năng

- Trang chủ và danh sách sản phẩm: `Home/Index`
- Chi tiết sản phẩm: `Home/Detail/{id}`
- Giỏ hàng: `Cart/Index`
- Thanh toán: `Cart/Checkout`
- Đăng nhập/đăng ký khách hàng: `User/Login`, `User/Register`
- Dashboard quản trị: `Admin/Index`
- Quản lý sản phẩm: `Admin/SanPham`
- Quản lý đơn hàng: `Admin/DonHang`
- Quản lý tồn kho: `Admin/TonKho`
- Dashboard nhân viên: `Staff/Index`

## Định hướng phát triển

- Tách cấu hình nhạy cảm khỏi `Web.config`.
- Bổ sung script khởi tạo database và dữ liệu mẫu.
- Thêm chức năng thanh toán online thực tế.
- Cải thiện phân quyền bằng ASP.NET Identity hoặc middleware riêng.
- Thêm logging và xử lý lỗi tập trung.
- Viết unit test/integration test cho giỏ hàng, đặt hàng và quản lý tồn kho.
- Tối ưu truy vấn Entity Framework ở các màn hình danh sách lớn.

## Đóng góp

Mọi đóng góp đều được hoan nghênh:

1. Fork repository.
2. Tạo branch mới cho tính năng hoặc lỗi cần sửa.
3. Commit thay đổi với thông điệp rõ ràng.
4. Tạo pull request và mô tả ngắn gọn nội dung thay đổi.

## Tác giả

Dự án được phát triển phục vụ mục đích học tập và thực hành xây dựng website thương mại điện tử bằng ASP.NET MVC.
