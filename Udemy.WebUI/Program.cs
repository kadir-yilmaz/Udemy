using AspNetCoreHero.ToastNotification;
using AspNetCoreHero.ToastNotification.Extensions;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication;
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
        opts.Events = new CookieAuthenticationEvents
        {
            OnValidatePrincipal = async context =>
            {
                if (context.Principal?.Identity?.IsAuthenticated != true)
                    return;

                var expiresAtString = context.Properties.GetTokenValue("expires_at");
                var shouldRefresh = string.IsNullOrEmpty(expiresAtString) ||
                    !DateTimeOffset.TryParse(
                        expiresAtString,
                        System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.RoundtripKind,
                        out var expiresAt) ||
                    expiresAt.ToUniversalTime() - DateTimeOffset.UtcNow <= TimeSpan.FromMinutes(5);

                if (!shouldRefresh)
                    return;

                var refreshToken = context.Properties.GetTokenValue("refresh_token");
                var identityService = context.HttpContext.RequestServices.GetRequiredService<IIdentityService>();
                var tokenResponse = await identityService.RefreshTokenAsync(refreshToken);

                if (tokenResponse != null && !string.IsNullOrEmpty(tokenResponse.AccessToken))
                {
                    var tokens = context.Properties.GetTokens().ToList();
                    void UpsertToken(string name, string value)
                    {
                        var existing = tokens.FirstOrDefault(t => t.Name == name);
                        if (existing != null) existing.Value = value;
                        else tokens.Add(new AuthenticationToken { Name = name, Value = value });
                    }

                    UpsertToken("access_token", tokenResponse.AccessToken);
                    if (!string.IsNullOrEmpty(tokenResponse.RefreshToken))
                    {
                        UpsertToken("refresh_token", tokenResponse.RefreshToken);
                    }
                    UpsertToken(
                        "expires_at",
                        DateTimeOffset.UtcNow.AddSeconds(tokenResponse.ExpiresIn)
                            .ToString("o", System.Globalization.CultureInfo.InvariantCulture));

                    context.Properties.StoreTokens(tokens);
                    context.ShouldRenew = true;
                }
                else
                {
                    // Refresh failed: clear dead cookie so anonymous/client-credential flows keep working
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                }
            }
        };
    });

// FluentValidation
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<CourseCreateInputValidator>();

// MVC + SEO Slug Route Constraints
builder.Services.AddControllersWithViews();
builder.Services.Configure<RouteOptions>(options =>
{
    options.LowercaseUrls = true;
    options.ConstraintMap.Add("courseSlug", typeof(Udemy.WebUI.Extensions.CourseSlugConstraint));
    options.ConstraintMap.Add("categorySlug", typeof(Udemy.WebUI.Extensions.CategorySlugConstraint));
});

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
    name: "course-detail-seo",
    pattern: "{slug:courseSlug}",
    defaults: new { controller = "Home", action = "DetailBySlug" });

app.MapControllerRoute(
    name: "category-seo",
    pattern: "{slug:categorySlug}",
    defaults: new { controller = "Home", action = "CoursesBySlug" });

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
