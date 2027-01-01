# Phần 1 — Docker

## Các lệnh mình đã dùng

| Việc cần làm | Lệnh |
|---|---|
| Tạo file `.env` (làm 1 lần) | `cp .env.example .env` rồi sửa lại `DB_PASSWORD` |
| Build riêng image cho API | `docker build -t eduhub-bt04-api:1.0 .` |
| Dựng và chạy hết hệ thống | `docker compose up -d --build` |
| Kiểm tra trạng thái container | `docker compose ps` |
| Theo dõi log | `docker compose logs -f api1` · `docker compose logs -f worker` |
| Vào psql trong PostgreSQL | `docker compose exec postgres psql -U eduhub eduhub` |
| Tắt nhưng giữ lại dữ liệu | `docker compose down` |
| Tắt và xoá luôn volume | `docker compose down -v` |

## Dockerfile multi-stage

- Ở stage `build`, mình dùng `mcr.microsoft.com/dotnet/sdk:10.0` (tầm 1,3 GB) để chạy `restore` và `publish`.
- Stage cuối chỉ copy thư mục `publish` qua `mcr.microsoft.com/dotnet/aspnet:10.0` (tầm 380 MB), nên image cuối không còn SDK hay source code.
- Mình copy `.csproj` và `dotnet restore` trước rồi mới copy code, nhờ vậy sửa code không bị tải lại gói NuGet.
- Có `USER $APP_UID` để app chạy dưới user thường, không chạy bằng `root`.
- Mở `EXPOSE 8080` và không nhúng connection string vào image; lúc chạy Compose sẽ truyền qua biến môi trường.
- File `.dockerignore` loại `bin/`, `obj/`, `.git/`, `.env` để tránh kéo rác và lọt mật khẩu vào image.

## compose.yaml

- `api1` và `api2` cấu hình `Host=postgres` (tên service) thay vì `localhost`, vì trong container thì `localhost` trỏ về chính nó.
- `postgres` có `healthcheck` dùng `pg_isready`, còn API đặt `depends_on` với `condition: service_healthy` nên phải đợi DB nhận kết nối được mới lên.
- Thư mục `sql/` mount vào `/docker-entrypoint-initdb.d` để Postgres chạy `01-schema.sql`, `02-seed.sql`, `03-email-log.sql` theo thứ tự, nhưng chỉ chạy lần đầu khi volume còn trống.
- Mật khẩu để ở `.env` (đã ignore trong `.gitignore`), trên repo chỉ giữ `.env.example`.
- Chỉ có Nginx mở cổng ra máy host (`8080:80`), còn PostgreSQL, Kafka và API chỉ giao tiếp trong network của Compose.

## Kiểm chứng dữ liệu còn sau down/up

```text
$ curl -s -X POST localhost:8080/api/v1/courses/4/registrations -H 'Content-Type: application/json' -d '{"memberId":5}'
{"id":8,"memberId":5,"courseId":4,"status":"pending"}

$ docker compose down          # xoá container và network, KHÔNG xoá volume pgdata
$ docker compose up -d
$ curl -s localhost:8080/api/v1/courses/4/registrations
[{"id":8,"memberId":5,"memberName":"Huỳnh Quốc Bảo","courseId":4,"status":"pending"}]
```

Dữ liệu vẫn còn vì nó nằm ở volume `eduhub-bt04_pgdata`, vòng đời tách biệt với container. Lần `up` sau volume đã có dữ liệu nên mấy file trong `sql/` không chạy lại nữa. Chỉ khi chạy `docker compose down -v` thì volume mới bị xoá, lúc đó lần `up` kế tiếp DB mới tạo lại từ `sql/`.