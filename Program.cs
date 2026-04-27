using Microsoft.EntityFrameworkCore;
using ProductionManagementSystem.Data;

var builder = WebApplication.CreateBuilder(args);

// Добавляем сервисы для MVC
builder.Services.AddControllersWithViews();

// РЕГИСТРАЦИЯ БАЗЫ ДАННЫХ - ПРАВИЛЬНЫЙ ВАРИАНТ
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

var app = builder.Build();

// Настройка конвейера HTTP
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();