using Microsoft.EntityFrameworkCore;
using SalesAnalyticsApp.Data;
using SalesAnalyticsApp.Middleware;
using SalesAnalyticsApp.Models;

var builder = WebApplication.CreateBuilder(args);


// КОНФИГУРАЦИЯ


builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
    .AddXmlFile("portal.xml", optional: true, reloadOnChange: true)
    .AddIniFile("notifications.ini", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables();

builder.Services.Configure<AppSettings>(builder.Configuration.GetSection("AppSettings"));

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=sales.db"));

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();


// MIDDLEWARE

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/error/{0}");
app.UseMiddleware<PortalHeaderMiddleware>();
app.UseCors();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();


// ERROR HANDLERS


app.MapGet("/error", (HttpContext context) =>
{
    return Results.Json(new { error = "Внутренняя ошибка сервера. Администратор уже уведомлён." }, statusCode: 500);
});

app.MapGet("/error/{code:int}", (int code) =>
{
    return code switch
    {
        400 => Results.Json(new { error = "Неверный запрос. Проверьте введённые данные." }, statusCode: 400),
        401 => Results.Json(new { error = "Требуется авторизация для доступа к этому ресурсу." }, statusCode: 401),
        403 => Results.Json(new { error = "Доступ запрещён. Недостаточно прав." }, statusCode: 403),
        404 => Results.Json(new { error = "Ресурс не найден. Проверьте URL." }, statusCode: 404),
        _ => Results.Json(new { error = $"Ошибка HTTP {code}. Обратитесь в поддержку." }, statusCode: code)
    };
});


// DATABASE


using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.Run();