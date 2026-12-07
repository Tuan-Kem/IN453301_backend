using EduHub.Api.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Text.Json.Serialization;
using EduHub.Api.Middleware;
using EduHub.Api.Services;
using Scalar.AspNetCore;
using EduHub.Api.Domain;

var builder = WebApplication.CreateBuilder(args);

// TODO(ch3a-T1): AddControllers and make enums travel as camelCase strings
//   (JsonStringEnumConverter with JsonNamingPolicy.CamelCase), so a status looks like "pending".
builder.Services.AddControllers().AddJsonOptions(o =>
    o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

// TODO(ch3a-T1): AddProblemDetails() and AddOpenApi(); optional: AddRouting(o => o.LowercaseUrls = true).
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddRouting(o => o.LowercaseUrls = true);   // Location: /api/courses/7, not /api/Courses/7

// TODO(ch3a-T1): AddDbContext<AppDbContext> with UseNpgsql(builder.Configuration.GetConnectionString("Default")).
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// TODO(ch3a-T1): register DI services: IClock -> SystemClock (Singleton);
//   ICourseRepository -> CourseRepository, ICourseService, IMemberService, IRegistrationService (Scoped).
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddScoped<ICourseRepository, CourseRepository>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddScoped<IRegistrationService, RegistrationService>();

var app = builder.Build();

// TODO(ch3a-T1): in Development only: MapOpenApi() and MapScalarApiReference().
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                 // /openapi/v1.json
    app.MapScalarApiReference();      // /scalar/v1
}
// TODO(ch3a-T1): in Development and when !EF.IsDesignTime: create a scope, get AppDbContext,
//   await db.Database.MigrateAsync() and await DbSeeder.SeedAsync(db).
//   (EF.IsDesignTime keeps "dotnet ef migrations add" from running the seeder.)
//   Write this block now but keep it commented out until T3 is done: without tables the seeder fails at start-up.
if (app.Environment.IsDevelopment() && !EF.IsDesignTime)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DbSeeder.SeedAsync(db);
}

// TODO(ch3a-T1): pipeline: UseExceptionHandler, UseStatusCodePages, UseMiddleware<RequestTimingMiddleware>, MapControllers.
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseMiddleware<RequestTimingMiddleware>();
app.MapControllers();
app.Run();
