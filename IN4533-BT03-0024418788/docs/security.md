# Phần 2 — Bảo mật

## 2.1 CORS

<!-- TODO(bt03-2.1): dán kết quả curl -i -X OPTIONS ... với Origin http://localhost:5173 và với một origin lạ.
     Giải thích ngắn: vì sao origin lạ không nhận được Access-Control-Allow-Origin. -->

Kết quả với `Origin: http://localhost:5173`:

```http
curl.exe -i -s -X OPTIONS http://localhost:5003/api/v1/courses -H "Origin: http://localhost:5173" -H "Access-Control-Request-Method: GET"

HTTP/1.1 204 No Content
Date: Thu, 31 Dec 2026 12:40:51 GMT
Server: Kestrel
Access-Control-Allow-Headers: Content-Type
Access-Control-Allow-Methods: GET,POST,PATCH
Access-Control-Allow-Origin: http://localhost:5173
Access-Control-Max-Age: 600
```

Kết quả với origin lạ `Origin: http://evil.example.com`:

```http
curl.exe -i -s -X OPTIONS http://localhost:5003/api/v1/courses -H "Origin: http://evil.example.com" -H "Access-Control-Request-Method: GET"

HTTP/1.1 204 No Content
Date: Thu, 31 Dec 2026 12:40:51 GMT
Server: Kestrel
```

**Giải thích:** Chính sách CORS (`EduHubWeb`) chỉ cho phép các origin nằm trong danh sách `Cors:AllowedOrigins` (`http://localhost:5173`). Khi nhận request từ origin lạ không khớp danh sách này, ASP.NET Core CORS middleware không thêm header `Access-Control-Allow-Origin` vào phản hồi, nên trình duyệt sẽ chặn mã JavaScript phía client đọc dữ liệu hoặc thực thi request cross-origin đó.

## 2.2 Rate limiting

<!-- TODO(bt03-2.2): nêu cấu hình (bao nhiêu lần / bao lâu, áp cho endpoint nào) và dán response 429. -->

- **Cấu hình:** Fixed Window policy `"writes"` giới hạn tối đa **5 requests / 60 giây** (`QueueLimit = 0`), `RejectionStatusCode = 429` kèm header `Retry-After` và body chuẩn Problem Details (`application/problem+json`).
- **Endpoint áp dụng:** `POST /api/v1/courses/{courseId:int}/registrations` và `PATCH /api/v1/registrations/{id:int}` (qua `.RequireRateLimiting("writes")`).

Response `429` nhận được ở request thứ 6 trong cùng cửa sổ 60 giây:

```http
HTTP/1.1 429 Too Many Requests
Content-Type: application/problem+json
Date: Thu, 31 Dec 2026 12:40:51 GMT
Server: Kestrel
Retry-After: 60
Transfer-Encoding: chunked

{"type":"https://tools.ietf.org/html/rfc6585#section-4","title":"Too Many Requests","status":429,"detail":"Too many write requests. Please wait and try again.","traceId":"00-045d8d123a726b706c30803683eea050-e00d074246e68c87-02"}
```

## 2.3 Secret và HTTPS

<!-- TODO(bt03-2.3): em để connection string ở đâu (user-secrets hay biến môi trường), lệnh đã dùng,
     và HTTPS redirection / HSTS bật trong môi trường nào. -->

- **Connection string & mật khẩu:** Đã xóa mật khẩu khỏi `src/EduHub.MiniApi/appsettings.json` và lưu chuỗi kết nối đầy đủ vào **.NET User Secrets** cho môi trường Development; với Docker Compose, mật khẩu PostgreSQL được đọc từ biến `${POSTGRES_PASSWORD}` trong file `.env` (đã nằm trong `.gitignore`, kèm file mẫu `.env.example`).
- **Lệnh đã dùng:**
  ```powershell
  dotnet user-secrets init --project src/EduHub.MiniApi
  dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=eduhub_bt03;Username=postgres;Password=postgres" --project src/EduHub.MiniApi
  ```
- **HTTPS redirection & HSTS:** `app.UseHsts()` và `app.UseHttpsRedirection()` được bật khi chạy **ngoài môi trường Development** (`if (!app.Environment.IsDevelopment())`).

## Vì sao truy vấn tham số chống được SQL injection?

<!-- TODO(bt03-2.3): trả lời trong 3–5 câu, có ví dụ một giá trị độc hại. -->

Truy vấn tham số (parameterized query) tách biệt hoàn toàn cấu trúc câu lệnh SQL với dữ liệu đầu vào do người dùng gửi lên. Database engine biên dịch trước câu lệnh SQL với các placeholder (ví dụ `@status` hoặc `$1`), rồi mới truyền giá trị tham số vào dưới dạng dữ liệu thuần túy chứ không ghép chuỗi để thực thi như mã SQL. Nhờ vậy, nếu kẻ tấn công truyền một giá trị độc hại như `cancelled'; DROP TABLE registrations; --`, hệ quản trị CSDL sẽ chỉ xem toàn bộ chuỗi đó là một giá trị chữ bình thường để so sánh hoặc lưu trữ, chứ không thực thi lệnh `DROP TABLE`.
