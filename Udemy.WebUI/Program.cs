using AspNetCoreHero.ToastNotification;
using AspNetCoreHero.ToastNotification.Extensions;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using StackExchange.Redis;
using Udemy.WebUI.Extensions;
using Udemy.WebUI.Handler;
using Udemy.WebUI.Helpers;
using Udemy.WebUI.Services.Abstract;
using Udemy.WebUI.Services.Concrete;
using Udemy.WebUI.Settings;
using Udemy.WebUI.Validators;

var builder = WebApplication.CreateBuilder(args);

// Options Pattern - appsettings.json'dan ayarları okuma
builder.Services.Configure<ServiceApiSettings>(builder.Configuration.GetSection("ServiceApiSettings"));
builder.Services.Configure<ClientSettings>(builder.Configuration.GetSection("ClientSettings"));

// HttpContextAccessor
builder.Services.AddHttpContextAccessor();

// Helpers
builder.Services.AddSingleton<PhotoHelper>();



// Handlers
builder.Services.AddScoped<ResourceOwnerPasswordTokenHandler>();
builder.Services.AddScoped<ClientCredentialTokenHandler>();

// HttpClient Services
builder.Services.AddHttpClientServices(builder.Configuration);

// DataProtection (multi-replica podlar arasi cookie anahtari paylasimi icin Redis)
var redisHost = builder.Configuration["RedisOptions:Host"];
var redisPort = builder.Configuration["RedisOptions:Port"] ?? "6379";
if (!string.IsNullOrWhiteSpace(redisHost))
{
    var redis = ConnectionMultiplexer.Connect($"{redisHost}:{redisPort},abortConnect=false");
    builder.Services.AddDataProtection()
        .SetApplicationName("Udemy.WebUI")
        .PersistKeysToStackExchangeRedis(redis, "UdemyWebUI-DataProtection-Keys");
}

// Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, opts =>
    {
        opts.LoginPath = "/Auth/SignIn";
        opts.ExpireTimeSpan = TimeSpan.FromDays(7);
        opts.SlidingExpiration = false;
        opts.Cookie.Name = "UdemyCookie";
    });

// FluentValidation
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<CourseCreateInputValidator>();

// MVC
builder.Services.AddControllersWithViews();

// Toast Notifications (AspNetCoreHero.ToastNotification - sag altta)
builder.Services.AddNotyf(config =>
{
    config.DurationInSeconds = 6;
    config.IsDismissable = true;
    config.Position = NotyfPosition.BottomRight;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseNotyf();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
