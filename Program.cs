using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Mcp;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

var builder = WebApplication.CreateBuilder(args);

// veritabanı bağlantısı appsettings.json içinde
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// e-posta onayı kullanmıyoruz, kayıt olan direkt giriş yapabilsin
builder.Services.AddDefaultIdentity<Kullanici>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;

        // admin şifresi "sau" olacağı için varsayılan şifre kurallarını gevşettim
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;

        options.User.RequireUniqueEmail = true;
    })
    .AddRoles<IdentityRole>()
    .AddErrorDescriber<TurkceIdentityHatalari>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// identity'nin hazır sayfaları yerine kendi yazdığım hesap sayfalarını kullan
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.LogoutPath = "/Hesap/Cikis";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";

    // api isteklerinde giriş sayfasına yönlendirmek yerine 401 / 403 dönsün
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});
// iş kuralları servis katmanında, controller'lar bunları kullanıyor
builder.Services.AddScoped<HayvanServisi>();
builder.Services.AddScoped<RandevuServisi>();

// mcp istemcileri cookie yerine kişisel anahtarla bağlanıyor
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpKimlikDogrulama>(McpKimlikDogrulama.SemaAdi, _ => { });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Mcp", policy => policy
        .AddAuthenticationSchemes(McpKimlikDogrulama.SemaAdi)
        .RequireAuthenticatedUser());
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .WithTools<KlinikAraclari>();

builder.Services.AddControllersWithViews(options =>
{
    // model binding hata mesajları varsayılan olarak ingilizce geliyor
    var mesajlar = options.ModelBindingMessageProvider;
    mesajlar.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
    mesajlar.SetMissingBindRequiredValueAccessor(alan => $"{alan} alanı zorunludur.");
    mesajlar.SetMissingKeyOrValueAccessor(() => "Bu alan zorunludur.");
    mesajlar.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' değeri {alan} için geçersiz.");
    mesajlar.SetUnknownValueIsInvalidAccessor(alan => $"{alan} için girilen değer geçersiz.");
    mesajlar.SetValueIsInvalidAccessor(deger => $"'{deger}' geçerli bir değer değil.");
    mesajlar.SetValueMustBeANumberAccessor(alan => $"{alan} alanına sayı girilmelidir.");
    mesajlar.SetNonPropertyAttemptedValueIsInvalidAccessor(deger => $"'{deger}' değeri geçersiz.");
    mesajlar.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Girilen değer geçersiz.");
    mesajlar.SetNonPropertyValueMustBeANumberAccessor(() => "Sayı girilmelidir.");
    mesajlar.SetMissingRequestBodyRequiredValueAccessor(() => "İstek gövdesi boş olamaz.");
});

// api'de eksik ya da hatalı alan gelirse diğer cevaplar gibi türkçe mesaj dönsün
builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(o =>
{
    o.InvalidModelStateResponseFactory = baglam =>
    {
        var hatalar = baglam.ModelState
            .Where(alan => alan.Value!.Errors.Count > 0)
            .ToDictionary(alan => alan.Key, alan => alan.Value!.Errors.Select(h => h.ErrorMessage).ToArray());

        return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(new { mesaj = "Gönderilen bilgiler eksik ya da hatalı.", hatalar });
    };
});

var app = builder.Build();

// açılışta migration'ları uygula, rolleri ve örnek verileri ekle
using (var scope = app.Services.CreateScope())
{
    await VeriTohumlama.CalistirAsync(scope.ServiceProvider);
}

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// hata sayfası sadece normal sayfalar için, api json döndürmeye devam etsin
app.UseWhen(context => !context.Request.Path.StartsWithSegments("/api") && !context.Request.Path.StartsWithSegments("/mcp"),
    sayfa => sayfa.UseStatusCodePagesWithReExecute("/Home/Durum/{0}"));
app.UseHttpsRedirection();

// yüklenen hayvan fotoğrafları derleme sırasında olmadığı için MapStaticAssets bunları sunmuyor
app.UseStaticFiles();

// tarih ve para birimi türkçe görünsün (10.12.2026, 1.250,00 gibi)
var turkce = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(turkce),
    SupportedCultures = [turkce],
    SupportedUICultures = [turkce]
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// mcp ucu, anahtar olmadan çağrılırsa 401 döner
app.MapMcp("/mcp").RequireAuthorization("Mcp");

app.Run();
