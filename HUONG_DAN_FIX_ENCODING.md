# HƯỚNG DẪN SỬA LỖI ENCODING (CHỮ BỊ LỖI)

## Vấn đề
Một số chỗ hiển thị chữ tiếng Việt bị lỗi (ví dụ: "KHUYáº³/4N MÃƒI" thay vì "KHUYẾN MÃI"), trong khi một số chỗ khác hiển thị đúng.

## Nguyên nhân
File `.cshtml` không được lưu với encoding UTF-8 trong Visual Studio.

## Cách sửa

### Cách 1: Lưu lại file với UTF-8 (Khuyến nghị)

1. Mở file bị lỗi trong Visual Studio
2. Vào **File** → **Advanced Save Options** (hoặc **File** → **Save As** → **Save with Encoding**)
3. Chọn **Unicode (UTF-8 with signature) - Codepage 65001**
4. Click **OK** và lưu file

### Cách 2: Sử dụng File → Save As

1. Mở file bị lỗi
2. Vào **File** → **Save As**
3. Click vào mũi tên bên cạnh nút **Save**
4. Chọn **Save with Encoding...**
5. Chọn **Unicode (UTF-8 with signature) - Codepage 65001**
6. Click **OK**

### Cách 3: Cấu hình mặc định cho Visual Studio

1. Vào **Tools** → **Options**
2. Chọn **Text Editor** → **General**
3. Tích vào **Auto-detect UTF-8 encoding without signature**
4. Hoặc vào **Text Editor** → **All Languages** → **General**
5. Tích vào **Auto-detect UTF-8 encoding without signature**

### Cách 4: Rebuild Project

1. **Build** → **Clean Solution**
2. **Build** → **Rebuild Solution**
3. Xóa cache browser (Ctrl + Shift + Delete)
4. Chạy lại project

## Các file cần kiểm tra

Các file sau có text tiếng Việt, cần đảm bảo được lưu với UTF-8:
- `Views/Shared/_Layout.cshtml`
- `Views/Home/Index.cshtml`
- `Views/Home/PVBanner.cshtml`
- `Views/Home/PVProductList.cshtml`
- `Views/Home/PVFeaturedProducts.cshtml`

## Kiểm tra encoding

Sau khi sửa, kiểm tra lại bằng cách:
1. Mở file trong Notepad++
2. Vào **Encoding** → Xem encoding hiện tại
3. Nếu không phải UTF-8, chọn **Encoding** → **Convert to UTF-8**
4. Lưu lại

## Lưu ý

- **UTF-8 with signature (BOM)**: Có thể gây vấn đề với một số server
- **UTF-8 without signature**: Khuyến nghị sử dụng
- Visual Studio thường tự động detect encoding, nhưng đôi khi cần set thủ công

