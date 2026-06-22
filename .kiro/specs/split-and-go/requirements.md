# Requirements Document

## Introduction

SplitAndGo là ứng dụng web chia tiền nhóm (group expense splitting) gồm hai thành phần tách biệt:
- **Back-end**: .NET 10 Web API với Swagger/OpenAPI, sử dụng EF Core Code First + Migration vào MySQL.
- **Front-end**: Next.js 16 (TypeScript, Tailwind CSS).

Hệ thống hỗ trợ xác thực người dùng **chỉ qua Google OAuth 2.0** (không dùng email/mật khẩu hay OTP), quản lý chuyến đi (Trip), chia chi tiêu (Expense), chốt sổ và gửi thông báo qua mail. Lưu trữ ảnh/QR trên Cloudinary.

---

## Glossary

- **System**: Hệ thống SplitAndGo.
- **API**: Back-end .NET Web API.
- **User**: Người dùng đã đăng nhập thành công qua Google OAuth.
- **Admin**: Người dùng có vai trò quản trị (Account Manager), có đầy đủ quyền của User.
- **Google_OAuth**: Luồng xác thực Authorization Code Flow của Google (scope: email, profile).
- **Google_ID**: Google Subject ID (`sub` claim trong `id_token`), dùng để định danh User duy nhất trong hệ thống.
- **Trip**: Chuyến đi do User tạo, chứa nhiều Expense và nhiều Member.
- **Member**: Thành viên trong một Trip. Có hai loại: Registered Member (có tài khoản) và Guest Member (chỉ có tên, không cần tài khoản).
- **Registered_Member**: Member có tài khoản User trong hệ thống.
- **Guest_Member**: Member chỉ có tên, không có tài khoản, không lưu vào bảng users.
- **Expense**: Khoản chi tiêu trong một Trip, có phân bổ số tiền cho từng Member.
- **Expense_Member**: Bản ghi lưu số tiền phân bổ của từng Member trong một Expense.
- **Payment_Info**: Thông tin thanh toán của User: QR tĩnh (ảnh upload Cloudinary) hoặc thông tin ngân hàng (để tạo QR động).
- **QR_Code**: Mã QR thanh toán — tĩnh (ảnh) hoặc động (tạo từ thông tin ngân hàng kèm số tiền + nội dung).
- **Cloudinary**: Dịch vụ lưu trữ ảnh và file.
- **Settlement**: Tổng hợp số tiền mỗi Member cần trả sau khi chốt Trip.
- **Payment_Record**: Bản ghi xác nhận User đã nhận tiền từ một Member.

---

## Requirements

### Requirement 1: Xác thực người dùng (Authentication)

**User Story:** As a visitor, I want to sign in using my Google account with a single click, so that I can access the application without creating a separate username or password.

#### Acceptance Criteria

1. WHEN a visitor opens the application, THE System SHALL display a single login option: a "Đăng nhập bằng Google" button; no other authentication method SHALL be presented on the login page.
2. WHEN a visitor clicks the "Đăng nhập bằng Google" button, THE System SHALL redirect the visitor to Google's OAuth 2.0 Authorization endpoint with scope `email profile`.
3. WHEN Google redirects back to the callback URL with a valid authorization code, THE System SHALL exchange the code for an `id_token`, verify the token's signature and claims (`aud`, `iss`, `exp`), and extract the user's `google_id` (sub claim), email, display name, and avatar URL from the token.
4. WHEN the extracted `google_id` does NOT match any existing User record, THE System SHALL automatically create a new User account using the Google profile data (email, display name, avatar URL) and assign the default role USER, then issue authentication tokens.
5. WHEN the extracted `google_id` DOES match an existing User record, THE System SHALL update the User's display name and avatar URL from the latest Google profile data, then issue authentication tokens.
6. WHEN authentication is successful (new or existing User), THE System SHALL issue a JWT access token valid for 15 minutes and a refresh token valid for 7 days, and redirect the visitor to the application dashboard.
7. IF the Google OAuth callback contains an error parameter or the `id_token` validation fails, THEN THE System SHALL redirect the visitor back to the login page with an error message indicating sign-in failed.
8. IF an unauthenticated request is made to a protected endpoint, THEN THE API SHALL return HTTP 401 Unauthorized.
9. WHEN a User's access token expires and the User presents a valid refresh token, THE System SHALL issue a new access token and optionally a new refresh token (rotation); IF the refresh token is invalid or expired, THE System SHALL return HTTP 401 and require the User to sign in again.
10. WHEN a User signs out, THE System SHALL invalidate the current refresh token server-side so it cannot be used to obtain new access tokens.

---

### Requirement 2: Thông tin thanh toán (Payment Info)

**User Story:** As a User, I want to configure my payment information (static QR image or bank account details), so that other members can pay me easily after a trip is settled.

#### Acceptance Criteria

1. WHEN a User uploads a QR image file of type JPEG or PNG with a size no greater than 5 MB, THE System SHALL upload the file to Cloudinary and store the returned public URL in the User's Payment_Info record; IF the Cloudinary upload fails, THEN THE System SHALL return an error and SHALL NOT update the Payment_Info record.
2. WHEN a User submits bank account details, THE System SHALL require bank name (max 100 characters), account number (max 50 characters), and account holder name (max 100 characters), and SHALL store those details in the User's Payment_Info record.
3. THE System SHALL allow a User to have at most one active Payment_Info record; IF a User attempts to create a second Payment_Info record via the creation endpoint, THEN THE API SHALL return HTTP 409 Conflict.
4. WHEN a User submits an update to their existing Payment_Info via the update endpoint, THE System SHALL replace the previous record fields with the new values.
5. WHEN the Settlement endpoint is called and the Trip owner has a Payment_Info record with bank account details, THE API SHALL generate a QR_Code URL using VietQR standard format by combining the bank code, account number, transfer amount, and a message string; the bank account details take precedence over a static QR image if both are present.
6. IF a User has uploaded a static QR image and does not have bank account details configured, THEN THE System SHALL return the static QR image URL as their payment QR in the Settlement response without generating a dynamic QR.

---

### Requirement 3: Quản lý chuyến đi (Trip Management)

**User Story:** As a User, I want to create and manage group trips, so that I can track all shared expenses for each outing.

#### Acceptance Criteria

1. WHEN a User submits a trip creation request with a name (1–200 characters) and optional cover image, THE System SHALL create a new Trip record owned by that User with status ACTIVE.
2. WHERE a cover image is provided as a JPEG or PNG file no larger than 5 MB, THE System SHALL upload the image to Cloudinary and store the returned URL in the Trip record; IF the Cloudinary upload fails, THEN THE System SHALL return an error and SHALL NOT create the Trip record.
3. THE System SHALL assign the creating User as the owner and first Registered_Member of the Trip automatically upon creation.
4. WHEN a User adds a member by providing an email address, IF the email belongs to an existing User account, THEN THE System SHALL record a Registered_Member entry linked to that User account.
5. WHEN a User adds a member by providing an email address that is NOT associated with any existing User account, THE System SHALL record a Registered_Member entry with invitation_status PENDING and trigger the invitation flow defined in Requirement 8.
6. WHEN a User adds a guest member by name only (1–100 characters), THE System SHALL record a Guest_Member entry containing only the display name, with no link to a User account.
7. THE System SHALL allow a Trip to contain any combination of Registered_Members and Guest_Members.
8. WHEN a User who owns a Trip requests to close (chốt) the Trip and the Trip has at least one Expense, THE System SHALL change the Trip status to SETTLED, record the settled_at timestamp, and calculate the Settlement for each Member.
9. IF a Trip owner attempts to settle a Trip that already has status SETTLED, THEN THE API SHALL return HTTP 409 Conflict.
10. WHILE a Trip status is SETTLED, THE System SHALL reject any request to add new Members or Expenses to that Trip with HTTP 409 Conflict.
11. IF a User requests to view a Trip they do not own and are not a Member of, THEN THE API SHALL return HTTP 403 Forbidden.
12. THE System SHALL provide a paginated list (default page size 20) of Trips owned by or participated in by the authenticated User, ordered by creation date descending.

---

### Requirement 4: Quản lý khoản chi tiêu (Expense Management)

**User Story:** As a Trip owner, I want to record and edit expenses with per-member breakdown, so that the final settlement is accurate.

#### Acceptance Criteria

1. WHEN a Trip owner submits an expense with a name (1–200 characters), a total amount greater than 0, and a list of Expense_Member entries each referencing a valid tripMemberId belonging to that Trip, THE System SHALL create an Expense record linked to the Trip.
2. THE System SHALL accept individual Expense_Member amounts that are zero or greater (non-negative decimal values).
3. WHEN an expense is submitted with per-member amounts and the sum of all Expense_Member amounts does not equal the total Expense amount, THE System SHALL save the record and include a `amountMismatch: true` field in the response body to indicate the discrepancy.
4. WHEN a Trip owner requests equal-split for an Expense with total amount T among N members where N ≥ 1, THE API SHALL return per-member amounts where the first N−1 members each receive `floor(T / N)` and the last member receives `T − (floor(T / N) × (N−1))`, so that the sum of all returned amounts equals T exactly.
5. IF a Trip owner requests equal-split for an Expense with N = 0 members, THEN THE API SHALL return HTTP 400 Bad Request with a message indicating at least one member is required.
6. WHEN a Trip owner submits an update to an existing Expense that belongs to their Trip and the Trip is ACTIVE, THE System SHALL replace all Expense_Member entries for that Expense with the updated values.
7. IF a Trip owner submits an update referencing an Expense that does not exist or does not belong to the specified Trip, THEN THE API SHALL return HTTP 404 Not Found.
8. IF a User who is not the Trip owner attempts to create, modify, or delete an Expense in that Trip, THEN THE API SHALL return HTTP 403 Forbidden.
9. WHILE a Trip status is SETTLED, THE System SHALL reject any request to create, modify, or delete Expenses for that Trip and return HTTP 409 Conflict.

---

### Requirement 5: Chốt chuyến đi và thanh toán (Settlement & Payment)

**User Story:** As a Trip owner, I want to finalize the trip and send payment details to members, so that everyone knows exactly how much they owe and how to pay.

#### Acceptance Criteria

1. WHEN a Trip is settled, THE System SHALL compute each Member's total share as the sum of that Member's Expense_Member amounts across all Expenses in the Trip.
2. WHEN a Trip is settled and the Trip owner has Payment_Info with bank account details, THE API SHALL generate a dynamic QR_Code URL for each Member's amount using VietQR standard format with the Member's display name as the transfer message; bank account details take precedence over a static QR image if both are present on the owner's Payment_Info.
3. WHEN a Trip is settled and the Trip owner has only a static QR image configured, THE System SHALL return the static QR image URL in the Settlement response for all Members.
4. WHEN a Trip owner requests to send a settlement email to a Registered_Member, THE System SHALL send an HTML email containing the trip name, the Member's total share amount, and the Trip owner's payment QR image or bank account details.
5. IF a Trip owner requests to send a settlement email and the Trip owner has no Payment_Info configured, THEN THE System SHALL return an error indicating payment information must be set up before sending settlement emails.
6. IF a Trip owner requests to send a settlement email to a Guest_Member who has no email address, THEN THE API SHALL return HTTP 400 Bad Request with a message indicating the member has no email address.
7. WHERE the Trip owner includes a `hideOtherMembers: true` flag in the send-email request, THE System SHALL omit other Members' names and amounts from the settlement email; WHERE the flag is absent or false, THE System SHALL include all Members' names and amounts in the email.
8. WHEN a Trip owner marks a Member as "paid" and that Member's current payment_status is UNPAID, THE System SHALL create a Payment_Record for that Member in that Trip and update the Member's payment status to PAID.
9. IF a Trip owner attempts to mark a Member as "paid" who already has payment_status PAID, THEN THE API SHALL return HTTP 409 Conflict.
10. THE System SHALL display the payment status (PAID / UNPAID) for each Member in the Trip settlement view.
11. IF a Trip owner attempts to settle a Trip that has no Expenses, THEN THE System SHALL return HTTP 422 Unprocessable Entity with a message indicating the Trip must have at least one Expense before settling, and the Trip status SHALL remain ACTIVE.

---

### Requirement 6: Lịch sử và hồ sơ (History & Profile)

**User Story:** As a User, I want to view my trip history and manage my profile, so that I can review past expenses and keep my information up to date.

#### Acceptance Criteria

1. THE System SHALL provide a paginated list (default page size 20) of all Trips the authenticated User owns or participates in, ordered by the later of the Trip's creation date or the most recent Expense creation date within the Trip, descending.
2. WHEN a User selects a Trip from the history list, THE System SHALL return the full Trip details including Trip name, status, cover image URL (if any), all Expenses with their per-Member allocations, and the Settlement breakdown per Member if the Trip is SETTLED.
3. WHEN a User submits updated profile information with a non-blank display name (1–100 characters), THE System SHALL update the User record; IF an avatar image (JPEG or PNG, max 5 MB) is provided, THE System SHALL upload it to Cloudinary and store the returned URL; THE API SHALL return the updated profile in the response.
4. IF a User submits a profile update with a blank or missing display name, THEN THE API SHALL return HTTP 400 Bad Request with a message indicating the display name is required.
5. WHEN a User updates their Payment_Info, THE System SHALL update the Payment_Info record as described in Requirement 2.
6. THE System SHALL allow a User to view their own profile including display name, email, avatar URL, and Payment_Info type (QR image or bank account).

---

### Requirement 7: Quản trị hệ thống (Admin)

**User Story:** As an Admin, I want to view the list of registered users, so that I can monitor platform activity.

#### Acceptance Criteria

1. THE System SHALL assign each User exactly one role: USER or ADMIN; the default role for newly registered Users is USER.
2. WHEN an Admin requests the user list, THE API SHALL return a paginated list (default page size 20, max page size 100) of all registered Users including their email, display name, registration date, and role.
3. IF a non-Admin User attempts to access any Admin-only endpoint, THEN THE API SHALL return HTTP 403 Forbidden.
4. THE System SHALL grant Admin users full access to all Trip and Expense features available to regular Users.
5. WHERE an Admin account is seeded during initial deployment, THE System SHALL create the Admin account using a predefined email address and ADMIN role read from application configuration (not hardcoded in source code); IF the required Admin email configuration key is absent at startup, THE System SHALL log a warning and continue startup without seeding an Admin account.

---

### Requirement 8: Mời thành viên qua mail (Member Invitation)

**User Story:** As a Trip owner, I want to invite members via email, so that registered users are automatically linked and can view the trip.

#### Acceptance Criteria

1. WHEN a Trip owner adds a member by providing a valid email address (matching standard RFC 5321 format) and the email is associated with an existing User account, THE System SHALL link the Member entry directly to that User account without sending an invitation email.
2. WHEN a Trip owner adds a member by providing a valid email address that is NOT associated with any existing User account, THE System SHALL send an invitation email to that address and store the Member entry with invitation_status PENDING.
3. IF a Trip owner attempts to add a member using an email address that is already present as a Member in the same Trip, THEN THE API SHALL return HTTP 409 Conflict with a message indicating the member already exists in this Trip.
4. WHEN an invited (PENDING) Member registers a new User account using the same email address, THE System SHALL automatically update the invitation_status to ACCEPTED and link that new User account to all existing PENDING Member entries for that email.
5. THE invitation email SHALL include: the Trip name, the inviting User's display name, and a link to the SplitAndGo registration or login page; IF the email delivery fails, THE System SHALL log the failure server-side and return an error response to the Trip owner indicating the invitation email could not be sent.

---

### Requirement 9: Yêu cầu phi chức năng (Non-Functional Requirements)

**User Story:** As a developer, I want the system to meet baseline quality standards, so that it is maintainable, secure, and performant.

#### Acceptance Criteria

1. THE API SHALL use EF Core Code First migrations to manage all database schema changes against a MySQL database; no manual schema modifications outside of migrations are permitted.
2. WHERE the application is running in the 'Development' environment, THE API SHALL expose all endpoints through Swagger/OpenAPI documentation accessible at the `/swagger` path.
3. IF the System needs to persist an authentication token or other sensitive credential, THEN THE System SHALL NOT store plaintext secrets in the database or logs; refresh tokens SHALL be stored as a secure hash (bcrypt cost factor ≥ 10 or equivalent).
4. WHERE the application is running in the 'Production' environment, THE System SHALL redirect all plain HTTP requests to HTTPS and SHALL NOT serve responses over unencrypted HTTP.
5. WHEN THE API returns an error response, THE System SHALL use a consistent JSON format containing at minimum a `status` integer field (HTTP status code) and a `message` string field; all error responses SHALL conform to this structure.
6. WHEN any unhandled exception occurs in the API, THE System SHALL log the full exception details server-side and return HTTP 500 with a generic error message that does not expose stack traces or internal implementation details to the client.
7. THE System SHALL store all uploaded images exclusively on Cloudinary; no image binary data or local file paths SHALL be persisted to the MySQL database or written to local server disk.
