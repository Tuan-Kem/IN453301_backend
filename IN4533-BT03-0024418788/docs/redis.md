# Phần 1.1 — Redis bằng Docker và redis-cli

<!-- TODO(bt03-1.1): ghi cách em dựng Redis (docker run hay docker compose) -->

Dựng PostgreSQL và Redis bằng `docker compose up -d` (dùng file `docker-compose.yml` có sẵn). Sau đó vào `redis-cli` bằng lệnh:

```powershell
docker compose exec redis redis-cli
```

## Lệnh đã chạy và kết quả

<!-- TODO(bt03-1.1): chạy trong redis-cli và chép lại lệnh + kết quả thật của máy em:
     PING, SET, GET, EXPIRE, TTL (gõ 2 lần cách nhau vài giây), SET ... EX 5 rồi GET sau 5 giây,
     INCR (2 lần), DEL, rồi GET và TTL của key vừa xoá. Mỗi lệnh một dòng: lệnh | kết quả | ý nghĩa. -->


| Lệnh | Kết quả | Ý nghĩa |
|---|---|---|
| `PING` | `PONG` | Kiểm tra kết nối tới Redis server thành công |
| `SET testkey "hello"` | `OK` | Lưu cặp key-value `testkey` = `"hello"` |
| `GET testkey` | `"hello"` | Đọc lại giá trị của key `testkey` |
| `EXPIRE testkey 20` | `(integer) 1` | Đặt thời gian hết hạn (TTL) cho `testkey` là 20 giây |
| `TTL testkey` | `(integer) 14` | Kiểm tra thời gian sống còn lại của `testkey` (còn 14s) |
| `TTL testkey` | `(integer) 7` | Gõ lại sau vài giây, TTL giảm xuống còn 7s |
| `SET temp "abc" EX 5` | `OK` | Tạo key `temp` kèm TTL 5 giây trong cùng 1 lệnh |
| `GET temp` | `(nil)` | Key `temp` đã hết hạn sau 5 giây và tự động bị xóa |
| `INCR counter` | `(integer) 1` | Tăng giá trị số nguyên của `counter` lên 1 |
| `INCR counter` | `(integer) 2` | Tăng tiếp giá trị của `counter` lên 2 |
| `DEL testkey` | `(integer) 0` | `testkey` đã tự hết hạn (20s) trước đó nên `DEL` trả về 0 key bị xóa |
| `GET testkey` | `(nil)` | Key `testkey` không còn tồn tại trong Redis |

| `TTL testkey` | `(integer) -2` | Key không tồn tại (`-2` nghĩa là key không có trong Redis) |

## Key của API trong Redis

<!-- TODO(bt03-1.2): sau khi gọi GET /api/v1/courses, dùng SCAN 0 MATCH eduhub:* và TTL để cho thấy
     key của API và TTL của nó. Sau một POST thành công, cho thấy key đã bị xoá (EXISTS trả 0). -->

Ảnh chụp: `docs/images/redis-cli.png`, `docs/images/x-cache.png`.
