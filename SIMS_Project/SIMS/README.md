# SIMS - Student Information Management System

Ứng dụng quản lý thông tin sinh viên xây dựng trên **ASP.NET Core MVC (.NET 8.0)**, lưu trữ dữ liệu bằng các file CSV trong thư mục `Data/`.

---

## 1. Đường dẫn cục bộ (Local URLs)

- **Home / Dashboard:** `https://localhost:7113/`
- **Login:** `https://localhost:7113/Account/Login`
- **Student Management:** `https://localhost:7113/Student`
- **Course Management:** `https://localhost:7113/Course`
- **Class Management:** `https://localhost:7113/Class`
- **Schedule & Timetable:** `https://localhost:7113/Schedule`
- **Class Timetable (theo từng lớp):** `https://localhost:7113/Schedule/ClassSchedule/{classId}`
- **Attendance:** `https://localhost:7113/Attendance`
- **Grades:** `https://localhost:7113/Grade`

---

## 2. Tài khoản đăng nhập (Lưu trong `Data/Users.csv`)

### Tài khoản quản trị & nhân viên

| Vai trò (Role) | Tên đăng nhập (Username) | Mật khẩu (Password) | Ghi chú |
| :--- | :--- | :--- | :--- |
| **Admin** | `admin` | `admin123` | Quản trị toàn hệ thống |
| **Staff** | `staff` | `staff123` | Quản lý sinh viên, lịch học, điểm |

### Tài khoản Giảng viên (12 tài khoản — tương ứng 12 môn học trong `Data/Courses.csv`)

| Tên đăng nhập (Username) | Mật khẩu (Password) | Môn / Lớp phụ trách |
| :--- | :--- | :--- |
| `teacher01` | `yourpassword` | `C001` — `SE1801` |
| `gv.nguyenminhtuan` | `teacher123` | `C002` — `SE1802` |
| `gv.tranthilan` | `teacher123` | `C003` — `SE1803` |
| `gv.lehoangnam` | `teacher123` | `C004` — `SE1804` |
| `gv.phamthuhuong` | `teacher123` | `C005` — `SE1805` |
| `gv.hoangducmanh` | `teacher123` | `C006` — `SE1806` |
| `gv.dophuongthao` | `teacher123` | `C007` — `SE1807` |
| `gv.vuquanghuy` | `teacher123` | `C008` — `SE1808` |
| `gv.buingochanh` | `teacher123` | `C009` — `SE1809` |
| `gv.dangtuananh` | `teacher123` | `C010` — `SE1810` |
| `gv.ngothanhha` | `teacher123` | `C011` — `SE1811` |
| `gv.trinhquocbao` | `teacher123` | `C012` — `SE1812` |

### Tài khoản Sinh viên (200 tài khoản — khớp 1-1 với 200 sinh viên `STU001` – `STU200` trong `Data/Students.csv`)

- **Tài khoản mẫu (`STU001`):** `student` / `student123`
- **Các tài khoản sinh viên khác (`STU002` – `STU200`):** định dạng `<ten>.stu<STT>` (ví dụ: `binh.stu002`, `hoa.stu003`, ..., `duc.stu200`) với mật khẩu mặc định `student123`.
- Chi tiết toàn bộ tài khoản được lưu trong `Data/Users.csv`.

---

## 3. Cách chạy dự án trên Visual Studio 2022

1. Cài đặt **Visual Studio 2022** (workload **ASP.NET and web development**) và **.NET 8.0 SDK**.
2. Mở file solution `SIMS_Project/SIMS/SIMS.sln`.
3. Trên thanh công cụ phía trên, chọn profile chạy **`https`** (để đảm bảo cookie Session hoạt động với `CookieSecurePolicy.Always`).
4. Nhấn **F5** hoặc **Ctrl + F5** để khởi chạy. Nếu được hỏi tin cậy chứng chỉ HTTPS nội bộ, chọn **Yes**.
5. Trình duyệt mở tại `https://localhost:7113/`, đăng nhập bằng một trong các tài khoản ở mục 2.

---

## 4. Dữ liệu & Tính năng chính

- **200 sinh viên** (`Data/Students.csv`), **12 môn học** (`Data/Courses.csv`), **12 lớp học** (`Data/Classes.csv`) và **200 lượt phân lớp** (`Data/ClassStudents.csv`).
- **24 buổi học** (`Data/Schedules.csv`) được tạo thực tế từ các lớp học, hỗ trợ xem **Thời khóa biểu theo từng lớp** (`/Schedule/ClassSchedule/{id}`).
- Khi thêm/sửa lớp học, **Class Start Date** và **Class End Date** sử dụng bộ chọn ngày (`type="date"`) thay cho nhập tay.

> **Lưu ý:** Đây là các tài khoản phát triển/kiểm thử (development test accounts), không sử dụng các mật khẩu này cho môi trường production.
