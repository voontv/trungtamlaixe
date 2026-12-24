# Bàn giao API thi tốt nghiệp

## Phạm vi

Các thay đổi phục vụ tìm học viên có thể cần dự thi tốt nghiệp và nhập điểm từ Excel. Đây là kết quả đào tạo tại cơ sở, không phải kết quả sát hạch quốc gia. Dữ liệu được truy cập bằng Entity Framework qua `GplxCsdtContext`; API không tự gửi báo cáo 2 (BC2).

## Quy tắc chọn học viên

Theo nghiệp vụ đã trao đổi, học viên đạt mới được nhập điểm. API đưa hồ sơ còn hiệu lực (`NguoiLX_HoSo.TrangThai = 1`) vào danh sách khi **ít nhất một** trong năm cột sau là `NULL`:

| Nội dung | Cột trong `NguoiLX_HoSo` |
|---|---|
| Lý thuyết | `DiemKQLyThuyet` |
| Mô phỏng | `DiemKQMoPhong` |
| Trong hình | `DiemKQHinh` |
| Tiến lùi chữ chi | `DiemKQTienLui` |
| Trên đường | `DiemKQThucHanh` |

Điểm `0` là một giá trị, không được xem là `NULL`. Không dùng `KetLuanCSDT`, `TT_XuLy` hay DAT để lọc. Danh sách là học viên **có thể cần dự thi**, không tự xác nhận các điều kiện dự thi khác.

## 1. Danh sách khóa và học viên

```http
POST /api/NguoiLxes/khoa-hoc-chua-hoan-thanh-tot-nghiep
Content-Type: application/json
```

```json
{
  "tu_ngay": "2026-01-01",
  "den_ngay": "2026-12-31",
  "ngay_thi": "2026-12-23",
  "hang_gplx": "B"
}
```

**Tên JSON dùng snake_case** theo cấu hình `SnakeJsonNamingPolicy` của dự án. Các ví dụ camelCase trước đây trong trao đổi cần đổi theo ví dụ này. Tất cả trường đều tùy chọn; gửi `{}` để bỏ các bộ lọc.

- `tu_ngay`, `den_ngay`: khoảng **ngày bế giảng** `KhoaHoc.NgayBG`, bao gồm cả hai ngày. Nếu cả hai có giá trị thì `tu_ngay` không được sau `den_ngay`.
- `ngay_thi`: ngày dự kiến thi. Ngày thi được sớm hơn bế giảng tối đa một ngày; thi cùng ngày hoặc sau bế giảng đều được. Ví dụ thi 23/12 thì nhận khóa bế giảng chậm nhất 24/12, kể cả khóa cũ. Nếu truyền ngày thi, khóa chưa có ngày bế giảng không được chọn.
- `hang_gplx`: lọc chính xác theo `NguoiLX_HoSo.HangGPLX` của học viên, không phải `KhoaHoc.HangDT`.

Không còn giới hạn mặc định 7 ngày. API trả về mảng khóa, mỗi khóa có `ma_khoa_hoc`, `ten_khoa_hoc`, `hang_dao_tao`, `ngay_be_giang`, `so_hoc_vien` và `hoc_viens`. Số học viên là số phần tử trong danh sách theo bộ lọc; `hang_dao_tao` của khóa là trường `KhoaHoc.HangDT`, có thể chứa nhiều hạng.

Mỗi học viên gồm STT, mã đăng ký, họ đệm, tên, họ tên, ngày sinh, số CCCD, địa chỉ cư trú, tên đơn vị hành chính nơi cư trú, ghi chú hồ sơ, khóa, hạng đào tạo và hạng GPLX. `ngay_sinh` giữ định dạng chuỗi gốc trong database. Nơi cư trú và ghi chú có thể trống.

API tổng hợp dùng POST; route GET tổng hợp phiên bản đã trao đổi trước đây không còn. Bộ lọc ngày chỉ áp dụng khi lấy danh sách tổng hợp, không có nghĩa hồ sơ đã đủ điều kiện dự thi.

## 2. Danh sách học viên của một khóa

```http
GET /api/NguoiLxes/chua-hoan-thanh-tot-nghiep/48012K261023?hangGplx=B
```

`hangGplx` là query parameter tùy chọn; bỏ đi để lấy mọi hạng trong khóa. API này không lọc ngày. Điều kiện thiếu điểm và cấu trúc học viên giống API tổng hợp.

## 3. Nhập bảng điểm Excel

```http
POST /api/NguoiLxHoSoes/ImportBangDiem
Content-Type: multipart/form-data

file: <file .xlsx hoặc .xlsm>
```

Đây là API đã có, được bổ sung để đọc mẫu bảng điểm mới có header nhiều dòng. Nhận tên đầy đủ hoặc viết tắt:

| Excel | Cột database |
|---|---|
| `MÃ HV` | `MaDK`, dùng để tìm hồ sơ |
| `MÃ KHÓA HỌC` | `MaKhoaHoc`, nếu có giá trị thì phải khớp hồ sơ |
| `LT` | `DiemKQLyThuyet` |
| `MP` | `DiemKQMoPhong` |
| `TH` | `DiemKQHinh` |
| `CC` | `DiemKQTienLui` |
| `TĐ` | `DiemKQThucHanh` |
| DAT `SÓ GIỜ` / `SỐ GIỜ` | `TGThucHanhDuong` |
| DAT `SỐ KM` | `TongQDThucHanh` |

Các ô điểm và DAT để trống giữ nguyên giá trị cũ; nếu có số thì cập nhật. Các cột DAT có thể thiếu hoặc để trống, do dữ liệu có thể đến từ phần mềm khác. File không bắt buộc có cột kết luận. Nếu không có kết luận từng dòng, API không tự suy ra đạt từ tên hoặc tiêu đề file, không tự đổi `KetLuanCSDT` hay `TT_XuLy`. Nếu file cũ có cột kết quả, logic nhận diện kết quả sẵn có vẫn được dùng. API không tự sinh số giấy, ngày cấp, thời gian bắt đầu/kết thúc hoặc gửi BC2.

Hệ thống kiểm tra lỗi điểm, mã trùng, hồ sơ không tồn tại và mã khóa không khớp trước khi lưu; nếu có lỗi thì không cập nhật phần còn lại của file. Kết quả trả về số dòng cập nhật, bỏ qua, lỗi và cảnh báo.

## 4. Cập nhật điểm bằng JSON

```http
POST /api/NguoiLxHoSoes/cap-nhat-diem-tot-nghiep
Authorization: Bearer <token>
Content-Type: application/json
```

```json
{
  "hoc_viens": [
    {
      "ma_dk": "48012-20260915-000131",
      "ma_khoa_hoc": "48012K261023",
      "diem_ly_thuyet": 30,
      "diem_mo_phong": 9.75,
      "diem_trong_hinh": 85,
      "diem_chu_chi": 7,
      "diem_tren_duong": 95,
      "dat_so_gio": null,
      "dat_so_km": null,
      "gio_thuc_hanh_hinh": 34,
      "km_thuc_hanh_hinh": 120
    }
  ]
}
```

Gửi một phần tử cho một học viên, hoặc nhiều phần tử cho tối đa 1.000 học viên. Mỗi dòng bắt buộc có mã học viên, mã khóa và ít nhất một giá trị số không âm. Các trường điểm hoặc DAT bỏ qua hay `null` giữ giá trị cũ; `0` được cập nhật. Không tự điền giờ/km theo hạng và không cập nhật kết luận, trạng thái xử lý, giấy tốt nghiệp hay BC2. Kiểm tra tất cả học viên hiệu lực, đúng khóa, không trùng và số hợp lệ trước khi lưu một lần; có lỗi thì không lưu danh sách. Thành công trả `so_hoc_vien`.

Các trường `gio_thuc_hanh_hinh` và `km_thuc_hanh_hinh` lần lượt cập nhật `TGThucHanhHinh` và `QDThucHanhHinh`. Mapping điểm và DAT như bảng Excel ở trên. API yêu cầu xác thực như các API ghi dữ liệu khác.

## Chọn database

Theo `GplxTenantProvider`, header `x-loai-xe: moto` chọn connection string `Gplx_XeMay`; không truyền hoặc giá trị khác chọn `Gplx_Oto`. Kiểm tra cấu hình tại môi trường đích trước khi chạy. Không sao chép `appsettings.json` trong workspace này sang môi trường khác: cấu hình kết nối là thay đổi môi trường riêng, không thuộc phần API bàn giao.

## File cần merge

- `Businesses/NguoiLxesBusinesses.cs`
- `Controllers/NguoiLxesController.cs`
- `DTO/request/KhoaHocChuaHoanThanhTotNghiepRequest.cs`
- `DTO/response/HocVienChuaHoanThanhTotNghiepResponse.cs`
- `DTO/response/KhoaHocChuaHoanThanhTotNghiepResponse.cs`
- `Businesses/NguoiLxHoSoesBusinesses.cs`
- `Ttlaixe.Tests/BangDiemImportTests.cs`
- `Controllers/NguoiLxHoSoesController.cs`
- `DTO/request/CapNhatDiemTotNghiepRequest.cs`
- `Ttlaixe.Tests/CapNhatDiemTotNghiepTests.cs`
- Tài liệu này.

Khi merge vào nhánh có thay đổi ở các file trên, giữ các xử lý hiện có và hợp nhất phần tương ứng; không ghi đè toàn bộ file một cách máy móc. API dùng các bảng hiện có, không có migration.

## Kiểm tra đã thực hiện

- Đối chiếu 103 học viên trong file mẫu với database ô tô mới: mã học viên và mã khóa đều khớp. Không thực hiện import thật vào database trong lúc kiểm tra.
- Đối chiếu điểm và DAT của hai hồ sơ mẫu với database; giá trị số có thể có chênh lệch biểu diễn do kiểu số lưu trữ.
- Bộ test hiện có và test đọc header Excel / DAT trống: 69/69 đạt. Chưa kiểm thử toàn bộ luồng HTTP nhập file trên môi trường đích.
