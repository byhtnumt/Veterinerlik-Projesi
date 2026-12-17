using System.Globalization;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using ModelContextProtocol.Protocol;
using VetKlinik.Mcp;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Servisler;

var builder = WebApplication.CreateBuilder(args);

// Bağlantı dizesi: şifresiz kısmı appsettings.json'da, şifre User Secrets'ta.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity: kendi Kullanici sınıfımız ve roller. Hazır Identity sayfalarını kullanmıyoruz (HesapController).
builder.Services.AddIdentity<Kullanici, IdentityRole>(options =>
    {
        // Ödevdeki admin şifresi "sau" olduğu için şifre kuralları gevşetildi.
        options.Password.RequiredLength = 3;
        options.Password.RequiredUniqueChars = 1;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;

        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// Giriş gerektiren bir sayfaya girişsiz gelen kişi Giris'e, yetkisi yetmeyen kişi ErisimEngellendi'ye yönlenir.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";
});

// Model bağlama hataları (örneğin sayı alanına harf yazılması) Türkçe gösterilsin.
// ---- REST API kimlik doğrulaması: JWT ----
// Site çerezle (Identity), API "Authorization: Bearer {token}" başlığıyla çalışır. İki yöntem yan yana durur;
// API controller'ları [Authorize(AuthenticationSchemes = JwtBearer)] ile yalnızca token kabul eder.
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtAyarlari>() ?? new JwtAyarlari();
var geciciAnahtar = string.IsNullOrWhiteSpace(jwt.Anahtar);
jwt.AnahtariHazirla();
builder.Services.AddSingleton(jwt);
builder.Services.AddScoped<TokenServisi>();

builder.Services.AddAuthentication()
    .AddJwtBearer(options =>
    {
        // Token'daki "sub" ve "role" talepleri .NET'in ClaimTypes.NameIdentifier / ClaimTypes.Role karşılıklarına çevrilir
        // (MapInboundClaims varsayılanı); böylece [Authorize(Roles = ...)] ve User.FindFirstValue site ile aynı çalışır.
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Yayinci,
            ValidAudience = jwt.Hedef,
            IssuerSigningKey = jwt.ImzaAnahtari,
            ValidateIssuerSigningKey = true,   // imza bizim anahtarımızla mı atılmış?
            ValidateLifetime = true,           // süresi dolmuş mu?
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

// ---- MCP sunucusu (/mcp): yapay zekâ asistanları için araçlar ----
// Stateless: her istek bağımsızdır, sunucu oturum tutmaz (JWT ile aynı mantık).
// Araçlar kullanıcıyı HttpContext'teki token'dan tanır.
builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer(o =>
    {
        o.ServerInfo = new Implementation { Name = "venpati", Title = "Venpati Veteriner Kliniği", Version = "1.0.0" };
        o.ServerInstructions = "Venpati veteriner kliniğinin üye asistanı. Randevu almak için sırayla: hayvanlarim, " +
                               "hekimler_ve_hizmetler, uygun_saatler, sonra kullanıcının onayıyla randevu_olustur. Saatler kliniğin yerel saatidir.";
    })
    .WithHttpTransport(o => o.Stateless = true)
    .WithTools<VenpatiAraclari>(VenpatiAraclari.Json);

// /mcp yalnızca JWT'si geçerli Üye'ye açık; token yoksa 401, rolü uymuyorsa 403.
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("McpUye", p => p
        .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme)
        .RequireAuthenticatedUser()
        .RequireRole(Roller.Uye));

// ---- Swagger: API belgesi ve deneme ekranı (/swagger) ----
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Venpati Veteriner Kliniği API",
        Version = "v1",
        Description = "Önce POST /api/hesap/token ile token alın, sağ üstteki Authorize düğmesine yapıştırın."
    });
    // Yalnızca /api ile başlayan uç noktalar belgeye girer (MVC sayfaları değil).
    c.DocInclusionPredicate((_, api) => api.RelativePath?.StartsWith("api/") == true);
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "POST /api/hesap/token yanıtındaki token"
    });
    c.AddSecurityRequirement(belge => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", belge)] = []
    });
    // Controller'lardaki /// açıklamaları Swagger'da görünsün.
    c.IncludeXmlComments(Assembly.GetExecutingAssembly());
});

builder.Services.AddScoped<FotografServisi>();
// Servis katmanı: iş kuralları burada; MVC, REST API ve MCP aynı servisleri kullanır.
builder.Services.AddScoped<RandevuServisi>();
builder.Services.AddScoped<EvcilHayvanServisi>();
builder.Services.AddScoped<AsiServisi>();
builder.Services.AddScoped<VeterinerServisi>();
builder.Services.AddScoped<RaporServisi>();

builder.Services.AddControllersWithViews(options =>
{
    var mesajlar = options.ModelBindingMessageProvider;
    mesajlar.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
    mesajlar.SetMissingBindRequiredValueAccessor(_ => "Bu alan zorunludur.");
    mesajlar.SetValueIsInvalidAccessor(deger => $"'{deger}' geçerli bir değer değil.");
    mesajlar.SetAttemptedValueIsInvalidAccessor((deger, _) => $"'{deger}' geçerli bir değer değil.");
    mesajlar.SetValueMustBeANumberAccessor(alan => $"{alan} bir sayı olmalıdır.");
    mesajlar.SetMissingKeyOrValueAccessor(() => "Bu alan zorunludur.");
})
    // JSON'da enum'lar sayı yerine adıyla yazılır: "Durum": "Bekliyor".
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        o.AllowInputFormatterExceptionMessages = false;   // ayrıştırma hatasında .NET iç ayrıntıları gösterilmesin
    })
    .ConfigureApiBehaviorOptions(o =>
    {
        // API'de doğrulama hatası: 400 + Türkçe ValidationProblemDetails.
        // JSON okunamayınca ASP.NET hem alanı hem de "dto zorunlu" hatası ekler; ikincisini atıp alanı Türkçe söyleriz.
        o.InvalidModelStateResponseFactory = baglam =>
        {
            var hatalar = baglam.ModelState
                .Where(k => k.Value!.Errors.Count > 0 && k.Key != "dto")
                .ToDictionary(
                    k => k.Key.TrimStart('$', '.'),
                    k => k.Value!.Errors
                        .Select(e => e.Exception is not null || e.ErrorMessage.StartsWith("The input was not valid")
                            ? "Değer geçersiz veya biçimi hatalı." : e.ErrorMessage)
                        .Distinct().ToArray());
            if (hatalar.Count == 0)
                hatalar[""] = ["İstek gövdesi okunamadı; geçerli bir JSON gönderin."];

            return new BadRequestObjectResult(new ValidationProblemDetails(hatalar)
            {
                Title = "Gönderilen veri geçersiz.",
                Status = StatusCodes.Status400BadRequest
            });
        };
    });

// Türkçe kültür, ama ondalık ayırıcı nokta: tarayıcının sayı kutusu (type="number") değeri "750.5" diye gönderir.
// Normal tr-TR kültüründe nokta binlik ayırıcı sayıldığı için bu 7505 okunurdu.
var kultur = (CultureInfo)CultureInfo.GetCultureInfo("tr-TR").Clone();
kultur.NumberFormat.NumberDecimalSeparator = ".";
kultur.NumberFormat.NumberGroupSeparator = "";

// Razor, Türkçe harfleri varsayılan olarak &#x15F; gibi kodlara çevirir; sayfa kaynağı okunur kalsın diye tüm harflere izin veriyoruz.
builder.Services.AddSingleton(HtmlEncoder.Create(UnicodeRanges.All));

var app = builder.Build();

// Migration'ları uygula, rolleri ve admin hesabını oluştur.
await BaslangicVerisi.OlusturAsync(app.Services);

if (geciciAnahtar)
    app.Logger.LogWarning("Jwt:Anahtar ayarlı değil; geçici bir imza anahtarı üretildi. Uygulama yeniden başlayınca token'lar geçersiz olur.");

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
    app.UseSwagger();
    app.UseSwaggerUI(o => o.DocumentTitle = "Venpati API");
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// MapStaticAssets yalnızca derleme anında var olan dosyaları sunar; sonradan yüklenen fotoğraflar (wwwroot/uploads) için gerekli.
app.UseStaticFiles();

// Her istek aynı kültürle işlenir (tarayıcının diline bakılmaz).
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(kultur),
    SupportedCultures = [kultur],
    SupportedUICultures = [kultur],
    RequestCultureProviders = []
});
app.UseRouting();

// Önce kimlik (kim olduğun), sonra yetki (neye izin var).
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// MCP uç noktası (Streamable HTTP).
app.MapMcp("/mcp").RequireAuthorization("McpUye");

// Area rotası önce gelmeli: /Admin/Hizmet/Duzenle/3 gibi adresler.
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
