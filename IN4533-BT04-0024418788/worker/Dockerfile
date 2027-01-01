# syntax=docker/dockerfile:1
# TODO(bt04-3.3): image for the email worker, same pattern as the API Dockerfile.
#   Build context = the project root (compose: build: { context: ., dockerfile: worker/Dockerfile }),
#   so paths start with worker/:  COPY worker/EduHub.EmailWorker.csproj worker/  ...
#   The worker has no HTTP endpoint: the final stage can use mcr.microsoft.com/dotnet/runtime:10.0.
#   ENTRYPOINT ["dotnet", "EduHub.EmailWorker.dll"]
# ---- Stage 1: Build bằng SDK (chỉ dùng lúc build, không nằm trong image cuối) ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy riêng file .csproj trước để Docker cache layer restore; đổi code không tải lại NuGet.
COPY worker/EduHub.EmailWorker.csproj worker/
RUN dotnet restore worker/EduHub.EmailWorker.csproj

# Copy toàn bộ mã nguồn của worker sau khi đã restore xong.
COPY worker/ worker/

# Biên dịch Release và xuất artifact vào /app/publish; --no-restore bỏ qua bước tải lại package.
RUN dotnet publish worker/EduHub.EmailWorker.csproj -c Release -o /app/publish --no-restore

# ---- Stage 2: Chạy bằng .NET runtime gọn nhẹ (không có SDK, không có ASP.NET) ----
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app

# Lấy toàn bộ file đã publish từ stage build sang /app của image cuối.
COPY --from=build /app/publish .

# Chạy tiến trình dưới non-root user ($APP_UID do base image cung cấp) để giảm rủi ro bảo mật.
USER $APP_UID

# Khởi chạy worker; connection string và cấu hình Kafka được truyền qua environment lúc chạy Compose.
ENTRYPOINT ["dotnet", "EduHub.EmailWorker.dll"]