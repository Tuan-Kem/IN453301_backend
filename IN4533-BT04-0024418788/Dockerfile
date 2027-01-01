# syntax=docker/dockerfile:1
# TODO(bt04-1.1): multi-stage image for the API in src/ (build context = this folder).
#
# Stage 1 "build" (FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build):
#   - WORKDIR /src
#   - COPY only src/EduHub.MiniApi.csproj, then RUN dotnet restore   (layer cache: restore only when packages change)
#   - COPY the rest of src/, then RUN dotnet publish ... -c Release -o /app/publish --no-restore
#
# Stage 2 (FROM mcr.microsoft.com/dotnet/aspnet:10.0):
#   - WORKDIR /app, COPY --from=build /app/publish .
#   - EXPOSE 8080
#   - USER $APP_UID                     (the image ships a non-root user; do not run as root)
#   - ENTRYPOINT ["dotnet", "EduHub.MiniApi.dll"]
#   - no password or connection string in this file: compose passes them at run time


# ---- Stage 1: Build ứng dụng bằng .NET SDK (chỉ dùng lúc build, không nằm trong image cuối) ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# copy file .csproj và restore trước để Docker cache layer này;
# chỉ chạy lại restore khi file project hoặc NuGet package thay đổi.
COPY src/EduHub.MiniApi.csproj src/
RUN dotnet restore src/EduHub.MiniApi.csproj

# Copy toàn bộ mã nguồn sau khi đã restore xong.
COPY src/ src/

# Biên dịch và đóng gói bản Release vào /app/publish;
# --no-restore tránh tải lại package vì đã restore ở bước trên.
RUN dotnet publish src/EduHub.MiniApi.csproj -c Release -o /app/publish --no-restore

# ---- Stage 2: Chạy ứng dụng trên ASP.NET Core runtime image (nhẹ hơn nhiều so với SDK) ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Lấy toàn bộ artifact đã publish từ stage "build" sang thư mục hiện tại (/app).
COPY --from=build /app/publish .

# Cấu hình Kestrel lắng nghe HTTP trên cổng 8080 bên trong container (khai báo rõ để dễ đọc).
ENV ASPNETCORE_HTTP_PORTS=8080

# Tài liệu hóa cổng 8080 mà container sẽ mở (không tự publish cổng ra host).
EXPOSE 8080

# Chuyển sang user không có quyền root (ID lấy từ biến môi trường $APP_UID của base image) để giảm rủi ro bảo mật.
USER $APP_UID

# Không nhúng connection string/secret vào image; truyền qua env/secrets ở Docker Compose hoặc orchestrator.
ENTRYPOINT ["dotnet", "EduHub.MiniApi.dll"]