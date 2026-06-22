# SPEC.md — SplitAndGo

> Tài liệu mô tả tổng quan kiến trúc, database schema và danh sách API cho dự án SplitAndGo.

---

## 1. Tổng quan dự án

**SplitAndGo** là ứng dụng web chia tiền nhóm (group expense splitting).

| Thành phần | Công nghệ |
|---|---|
| Back-end | .NET 10 Web API (SplitAndGo.API) |
| API Docs | Swagger / OpenAPI |
| Front-end | Next.js 16 + TypeScript + Tailwind CSS |
| Database | MySQL (Ubuntu server, quản lý bằng Navicat Premium) |
| ORM | EF Core Code First + Migration |
| Lưu trữ ảnh/QR | Cloudinary |
| Xác thực | Google OAuth 2.0 (đăng nhập bằng tài khoản Google) |
| Email | SMTP (gửi lời mời, thông tin chốt chuyến) |

---

## 2. Cấu trúc thư mục

```
SplitAndGo/
├── SPEC.md                         ← Tài liệu này
├── .kiro/
│   └── specs/
│       └── split-and-go/
│           ├── requirements.md
│           └── .config.kiro
│
├── backend/                        ← .NET 10 Web API
│   ├── SplitAndGo.API.csproj
│   ├── Program.cs
│   ├── appsettings.json
│   ├── appsettings.Development.json
│   │
│   ├── Controllers/                ← API Controllers
│   │   ├── AuthController.cs
│   │   ├── UsersController.cs
│   │   ├── TripsController.cs
│   │   ├── ExpensesController.cs
│   │   ├── SettlementsController.cs
│   │   └── AdminController.cs
│   │
│   ├── Models/                     ← EF Core Entity classes
│   │   ├── User.cs
│   │   ├── PaymentInfo.cs
│   │   ├── Trip.cs
│   │   ├── TripMember.cs
│   │   ├── Expense.cs
│   │   ├── ExpenseMember.cs
│   │   └── PaymentRecord.cs
│   │
│   ├── DTOs/                       ← Request / Response DTOs
│   │   ├── Auth/
│   │   ├── Users/
│   │   ├── Trips/
│   │   ├── Expenses/
│   │   └── Settlements/
│   │
│   ├── Data/
│   │   └── AppDbContext.cs         ← EF Core DbContext
│   │
│   ├── Migrations/                 ← EF Core Migrations (auto-generated)
│   │
│   ├── Services/                   ← Business logic services
│   │   ├── AuthService.cs
│   │   ├── GoogleAuthService.cs
│   │   ├── EmailService.cs
│   │   ├── CloudinaryService.cs
│   │   ├── QrService.cs
│   │   ├── TripService.cs
│   │   ├── ExpenseService.cs
│   │   └── SettlementService.cs
│   │
│   └── Helpers/
│       └── JwtHelper.cs
│
└── frontend/                       ← Next.js 16 App Router
    ├── package.json
    ├── next.config.ts
    ├── tsconfig.json
    └── src/
        └── app/
            ├── layout.tsx
            ├── page.tsx            ← Landing / redirect
            ├── (auth)/
            │   └── login/          ← Trang đăng nhập (nút "Đăng nhập bằng Google")
            ├── (app)/
            │   ├── dashboard/      ← Danh sách chuyến đi
            │   ├── trips/
            │   │   ├── new/        ← Tạo chuyến mới
            │   │   └── [id]/
            │   │       ├── page.tsx          ← Chi tiết chuyến
            │   │       ├── expenses/
            │   │       │   ├── new/
            │   │       │   └── [expenseId]/edit/
            │   │       └── settlement/       ← Chốt & thanh toán
            │   └── profile/        ← Hồ sơ & thông tin thanh toán
            └── admin/
                └── users/          ← Danh sách người dùng (Admin)
```

---

## 3. Database Schema

> Áp dụng **EF Core Code First**, tất cả thay đổi schema qua Migration.
> Collation: `utf8mb4_unicode_ci`, Engine: InnoDB.

---

### 3.1 Bảng `users`

| Cột | Kiểu | Ghi chú |
|---|---|---|
| `id` | CHAR(36) PK | GUID |
| `email` | VARCHAR(255) UNIQUE NOT NULL | Email Google |
| `google_id` | VARCHAR(100) UNIQUE NOT NULL | Google Subject ID |
| `display_name` | VARCHAR(100) NOT NULL | Tên hiển thị (lấy từ Google profile) |
| `avatar_url` | VARCHAR(500) NULL | URL ảnh đại diện (lấy từ Google hoặc upload Cloudinary) |
| `role` | ENUM('USER','ADMIN') NOT NULL DEFAULT 'USER' | Vai trò |
| `is_active` | TINYINT(1) NOT NULL DEFAULT 1 | Tài khoản còn hoạt động |
| `created_at` | DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP | |
| `updated_at` | DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP | |

---

### 3.2 Bảng `payment_infos`

| Cột | Kiểu | Ghi chú |
|---|---|---|
| `id` | CHAR(36) PK | GUID |
| `user_id` | CHAR(36) NOT NULL FK → `users.id` | 1-1 với user |
| `type` | ENUM('STATIC_QR','BANK_ACCOUNT') NOT NULL | Loại thông tin |
| `qr_image_url` | VARCHAR(500) NULL | URL ảnh QR tĩnh trên Cloudinary |
| `bank_name` | VARCHAR(100) NULL | Tên ngân hàng |
| `account_number` | VARCHAR(50) NULL | Số tài khoản |
| `account_holder` | VARCHAR(100) NULL | Tên chủ tài khoản |
| `created_at` | DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP | |
| `updated_at` | DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP | |

Unique constraint: `(user_id)`.

---

### 3.3 Bảng `trips`

| Cột | Kiểu | Ghi chú |
|---|---|---|
| `id` | CHAR(36) PK | GUID |
| `owner_id` | CHAR(36) NOT NULL FK → `users.id` | Người tạo chuyến |
| `name` | VARCHAR(200) NOT NULL | Tên chuyến đi |
| `cover_image_url` | VARCHAR(500) NULL | Ảnh nền trên Cloudinary |
| `status` | ENUM('ACTIVE','SETTLED') NOT NULL DEFAULT 'ACTIVE' | Trạng thái |
| `settled_at` | DATETIME NULL | Thời điểm chốt |
| `created_at` | DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP | |
| `updated_at` | DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP | |

---

### 3.4 Bảng `trip_members`

| Cột | Kiểu | Ghi chú |
|---|---|---|
| `id` | CHAR(36) PK | GUID |
| `trip_id` | CHAR(36) NOT NULL FK → `trips.id` | Chuyến đi |
| `user_id` | CHAR(36) NULL FK → `users.id` | NULL nếu là Guest |
| `guest_name` | VARCHAR(100) NULL | Tên khách (nếu là Guest) |
| `member_type` | ENUM('REGISTERED','GUEST') NOT NULL | Loại thành viên |
| `invitation_email` | VARCHAR(255) NULL | Email mời (khi chưa có tài khoản) |
| `invitation_status` | ENUM('NONE','PENDING','ACCEPTED') NOT NULL DEFAULT 'NONE' | Trạng thái lời mời |
| `payment_status` | ENUM('UNPAID','PAID') NOT NULL DEFAULT 'UNPAID' | Đã trả tiền chưa |
| `created_at` | DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP | |

Unique constraint: `(trip_id, user_id)` WHERE `user_id IS NOT NULL`.
Check: `(user_id IS NOT NULL AND member_type = 'REGISTERED') OR (guest_name IS NOT NULL AND member_type = 'GUEST')`.

---

### 3.5 Bảng `expenses`

| Cột | Kiểu | Ghi chú |
|---|---|---|
| `id` | CHAR(36) PK | GUID |
| `trip_id` | CHAR(36) NOT NULL FK → `trips.id` | Chuyến đi |
| `name` | VARCHAR(200) NOT NULL | Tên khoản (Ăn uống, Phim, ...) |
| `total_amount` | DECIMAL(15,2) NOT NULL | Tổng số tiền khoản |
| `created_by` | CHAR(36) NOT NULL FK → `users.id` | Người tạo khoản |
| `created_at` | DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP | |
| `updated_at` | DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP | |

---

### 3.6 Bảng `expense_members`

| Cột | Kiểu | Ghi chú |
|---|---|---|
| `id` | CHAR(36) PK | GUID |
| `expense_id` | CHAR(36) NOT NULL FK → `expenses.id` | Khoản chi |
| `trip_member_id` | CHAR(36) NOT NULL FK → `trip_members.id` | Thành viên |
| `amount` | DECIMAL(15,2) NOT NULL DEFAULT 0 | Số tiền phân bổ |

Unique constraint: `(expense_id, trip_member_id)`.

---

### 3.7 Bảng `payment_records`

| Cột | Kiểu | Ghi chú |
|---|---|---|
| `id` | CHAR(36) PK | GUID |
| `trip_id` | CHAR(36) NOT NULL FK → `trips.id` | Chuyến đi |
| `trip_member_id` | CHAR(36) NOT NULL FK → `trip_members.id` | Member đã trả |
| `confirmed_by` | CHAR(36) NOT NULL FK → `users.id` | Owner xác nhận |
| `confirmed_at` | DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP | |

Unique constraint: `(trip_id, trip_member_id)`.

---

### Sơ đồ quan hệ (ERD — tóm tắt)

```
users ──< payment_infos          (1-1)
users ──< trips                  (owner)
users ──< trip_members           (registered member)
trips ──< trip_members
trips ──< expenses
expenses ──< expense_members
trip_members ──< expense_members
trip_members ──< payment_records
trips ──< payment_records
users ──< payment_records        (confirmed_by)
```

---

## 4. Danh sách API chính

> Base path: `/api/v1`
> Authentication: Bearer JWT (trừ các endpoint public)

---

### 4.1 Auth — `/api/v1/auth`

| Method | Endpoint | Mô tả | Auth |
|---|---|---|---|
| GET | `/auth/google` | Redirect người dùng đến trang đăng nhập Google OAuth | Public |
| GET | `/auth/google/callback` | Google callback — xác thực token, tạo/cập nhật User, trả về JWT | Public |
| POST | `/auth/logout` | Huỷ session phía server (blacklist JWT nếu cần) | User |

**Flow đăng nhập Google OAuth:**
1. Front-end redirect người dùng đến `/auth/google`.
2. Server redirect đến Google Authorization URL (scope: `email profile`).
3. Google redirect về `/auth/google/callback?code=...`.
4. Server đổi `code` lấy `id_token`, xác thực, upsert bản ghi `users` (theo `google_id`).
5. Server phát JWT (access token 15 phút + refresh token 7 ngày) và redirect về Front-end kèm token.

---

### 4.2 Users / Profile — `/api/v1/users`

| Method | Endpoint | Mô tả | Auth |
|---|---|---|---|
| GET | `/users/me` | Lấy thông tin profile hiện tại | User |
| PATCH | `/users/me` | Cập nhật display name, avatar | User |
| GET | `/users/me/payment-info` | Lấy Payment Info của User | User |
| PUT | `/users/me/payment-info` | Tạo hoặc cập nhật Payment Info | User |
| POST | `/users/me/payment-info/upload-qr` | Upload ảnh QR tĩnh lên Cloudinary | User |

---

### 4.3 Trips — `/api/v1/trips`

| Method | Endpoint | Mô tả | Auth |
|---|---|---|---|
| GET | `/trips` | Danh sách Trip của User (phân trang) | User |
| POST | `/trips` | Tạo Trip mới | User |
| GET | `/trips/{tripId}` | Chi tiết Trip | Member |
| PATCH | `/trips/{tripId}` | Cập nhật tên, ảnh nền | Owner |
| POST | `/trips/{tripId}/upload-cover` | Upload ảnh nền lên Cloudinary | Owner |
| POST | `/trips/{tripId}/settle` | Chốt chuyến đi | Owner |

---

### 4.4 Trip Members — `/api/v1/trips/{tripId}/members`

| Method | Endpoint | Mô tả | Auth |
|---|---|---|---|
| GET | `/trips/{tripId}/members` | Danh sách thành viên | Member |
| POST | `/trips/{tripId}/members` | Thêm thành viên (registered hoặc guest) | Owner |
| DELETE | `/trips/{tripId}/members/{memberId}` | Xóa thành viên | Owner |

**Request body thêm thành viên:**
```json
// Registered (có mail):
{ "type": "REGISTERED", "email": "friend@example.com" }

// Guest (1-and-done):
{ "type": "GUEST", "guestName": "Anh Tèo" }
```

---

### 4.5 Expenses — `/api/v1/trips/{tripId}/expenses`

| Method | Endpoint | Mô tả | Auth |
|---|---|---|---|
| GET | `/trips/{tripId}/expenses` | Danh sách Expense của Trip | Member |
| POST | `/trips/{tripId}/expenses` | Tạo Expense mới | Owner |
| GET | `/trips/{tripId}/expenses/{expenseId}` | Chi tiết Expense | Member |
| PUT | `/trips/{tripId}/expenses/{expenseId}` | Cập nhật Expense | Owner |
| DELETE | `/trips/{tripId}/expenses/{expenseId}` | Xóa Expense | Owner |
| POST | `/trips/{tripId}/expenses/split-equal` | Tính chia đều, trả về array amount | Owner |

**Request body tạo Expense:**
```json
{
  "name": "Ăn tối",
  "totalAmount": 500000,
  "members": [
    { "tripMemberId": "...", "amount": 200000 },
    { "tripMemberId": "...", "amount": 300000 }
  ]
}
```

---

### 4.6 Settlements — `/api/v1/trips/{tripId}/settlement`

| Method | Endpoint | Mô tả | Auth |
|---|---|---|---|
| GET | `/trips/{tripId}/settlement` | Kết quả chốt: tổng từng member, QR | Member |
| POST | `/trips/{tripId}/settlement/send-email/{memberId}` | Gửi mail chi tiết cho Member | Owner |
| POST | `/trips/{tripId}/settlement/confirm-payment/{memberId}` | Tick xác nhận Member đã trả | Owner |

**Response settlement (ví dụ):**
```json
{
  "tripId": "...",
  "members": [
    {
      "tripMemberId": "...",
      "displayName": "Nguyễn Văn A",
      "totalAmount": 350000,
      "paymentStatus": "UNPAID",
      "qrCodeUrl": "https://..." 
    }
  ]
}
```

---

### 4.7 Admin — `/api/v1/admin`

| Method | Endpoint | Mô tả | Auth |
|---|---|---|---|
| GET | `/admin/users` | Danh sách tất cả User (phân trang) | Admin |
| PATCH | `/admin/users/{userId}/role` | Thay đổi role User | Admin |

---

## 5. Ghi chú kỹ thuật bổ sung

### Xác thực & Bảo mật
- Đăng nhập duy nhất qua **Google OAuth 2.0** (Authorization Code Flow, scope `email profile`).
- JWT: access token (15 phút) + refresh token (7 ngày), lưu refresh token trong DB.
- `google_id` (Google Subject ID) dùng để upsert User — không lưu mật khẩu hay OTP.
- Cấu hình Google OAuth trong `appsettings.json` (key: `GoogleAuth:ClientId`, `GoogleAuth:ClientSecret`, `GoogleAuth:RedirectUri`).
- Rate limit: tối đa 20 request/phút trên các endpoint auth public.

### EF Core Code First
- `AppDbContext` đặt trong `Data/AppDbContext.cs`.
- Chạy migration: `dotnet ef migrations add <Name>` + `dotnet ef database update`.
- Connection string cấu hình trong `appsettings.json` (key: `ConnectionStrings:DefaultConnection`).

### Cloudinary
- Upload ảnh qua `CloudinaryService`, lưu URL trả về vào DB.
- Sử dụng `CloudinaryDotNet` NuGet package.

### QR Động (VietQR)
- Tích hợp VietQR standard (EMVCo QR) hoặc gọi API `img.vietqr.io/image/{bankCode}-{accountNo}-{template}.png?amount={amount}&addInfo={message}`.
- Endpoint tạo QR trả về URL ảnh (không lưu DB, generate on-the-fly).

### Email
- Sử dụng `MailKit` NuGet package.
- Template email dạng HTML.
- Cấu hình SMTP trong `appsettings.json` (key: `Email:SmtpHost`, `Email:SmtpPort`, `Email:Username`, `Email:Password`).

---

*Tài liệu này được tạo tự động theo yêu cầu dự án. Cập nhật khi schema hoặc API thay đổi.*
