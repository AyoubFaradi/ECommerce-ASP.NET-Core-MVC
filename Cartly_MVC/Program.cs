using System.Globalization;
using System.Threading.RateLimiting;
using Cartly_MVC.Controllers;
using Cartly_MVC.Data;
using Cartly_MVC.Extensions;
using Cartly_MVC.Middlewares;
using Cartly_MVC.Models;
using Cartly_MVC.Repositories;
using Cartly_MVC.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- Base de données ----------
string connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("La chaîne de connexion 'DefaultConnection' est absente.");
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));

// ---------- Authentification (ASP.NET Core Identity) ----------
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddErrorDescriber<FrenchIdentityErrorDescriber>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// Un compte désactivé ou un rôle modifié est pris en compte en une minute au maximum.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromMinutes(1));

// ---------- Accès aux données ----------
builder.Services.AddScoped<IProductRepository, ProductRepository>();

// ---------- Services métier ----------
builder.Services.Configure<StoreSettings>(builder.Configuration.GetSection("Store"));
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<ImageService>();
builder.Services.AddScoped<ReviewService>();
builder.Services.AddScoped<PromotionService>();
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<StockService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<DashboardService>();

// ---------- Assistant IA ----------
builder.Services.Configure<AzureOpenAISettings>(builder.Configuration.GetSection("AzureOpenAI"));
builder.Services.AddScoped<IAIChatService, AIChatService>();
builder.Services.AddScoped<ChatService>();

// Chaque question est facturée par Azure : 10 questions par minute et par client au maximum.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(ChatController.RateLimitPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.GetUserId(),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

// ---------- MVC ----------
builder.Services.AddControllersWithViews(options =>
{
    // Vérifie le jeton antiforgery de tous les formulaires POST.
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());

    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(_ => "Ce champ est obligatoire.");
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((value, _) => $"La valeur « {value} » n'est pas valide.");
    options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(_ => "Saisissez un nombre.");
});

var app = builder.Build();

// ---------- Traitement des requêtes ----------
// Placé en premier : il voit la requête avant les autres middlewares, et la réponse après eux.
app.UseMiddleware<RequestLoggingMiddleware>();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/Home/StatusPage/{0}");

// Langue et devise du site.
var store = app.Configuration.GetSection("Store").Get<StoreSettings>() ?? new StoreSettings();
var culture = new CultureInfo(store.Culture);
culture.NumberFormat.CurrencySymbol = store.Currency;
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new(culture),
    SupportedCultures = [culture],
    SupportedUICultures = [culture]
});

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// ---------- Migrations et données initiales ----------
using (IServiceScope scope = app.Services.CreateScope())
{
    await DbInitializer.InitializeAsync(scope.ServiceProvider, app.Environment.IsDevelopment());
}

app.Run();
