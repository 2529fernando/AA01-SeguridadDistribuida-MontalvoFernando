using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;

var b = WebApplication.CreateBuilder(args);
var c = b.Configuration;
InternalAccess.Validate(c); // Validate Internal:Key configuration (minimum 32 characters)
var validation = JwtSetup.Parameters(c);
b.Services.AddDbContext<AuthDb>(o => o.UseSqlServer(c.GetConnectionString("Default")));
b.Services.AddIdentityCore<AppUser>(o => {
    o.User.RequireUniqueEmail = true;
    o.Password.RequiredLength = 10; o.Password.RequireDigit = true; o.Password.RequireUppercase = true;
    o.Password.RequireLowercase = true; o.Password.RequireNonAlphanumeric = true;
    o.Lockout.AllowedForNewUsers = true; o.Lockout.MaxFailedAccessAttempts = 5;
    o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
}).AddRoles<IdentityRole>().AddEntityFrameworkStores<AuthDb>().AddDefaultTokenProviders();
b.Services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromMinutes(15));
var auth = b.Services.AddAuthentication(o => {
    o.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    o.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(o => {
    o.MapInboundClaims = false; o.TokenValidationParameters = validation;
    o.Events = new JwtBearerEvents { OnTokenValidated = async ctx => {
        var users = ctx.HttpContext.RequestServices.GetRequiredService<UserManager<AppUser>>();
        var user = await users.FindByIdAsync(ctx.Principal?.FindFirstValue("sub") ?? "");
        if (user is null || !user.Enabled || !user.ProfileReady || user.SecurityStamp != ctx.Principal?.FindFirstValue("stamp")) ctx.Fail("Sesión revocada.");
    }};
}).AddCookie("External", o => { o.Cookie.HttpOnly = true; o.Cookie.SecurePolicy = CookieSecurePolicy.Always; o.ExpireTimeSpan = TimeSpan.FromMinutes(5); });
if (!string.IsNullOrWhiteSpace(c["Google:ClientId"]) && !string.IsNullOrWhiteSpace(c["Google:ClientSecret"])) {
    auth.AddOpenIdConnect("Google", o => {
        o.Authority = "https://accounts.google.com"; o.ClientId = c["Google:ClientId"]!; o.ClientSecret = c["Google:ClientSecret"]!;
        o.SignInScheme = "External"; o.CallbackPath = "/signin-google"; o.ResponseType = OpenIdConnectResponseType.Code;
        o.UsePkce = true; o.MapInboundClaims = false; o.SaveTokens = false;
        o.Scope.Clear(); o.Scope.Add("openid"); o.Scope.Add("email"); o.Scope.Add("profile");
        o.TokenValidationParameters = new TokenValidationParameters { ValidateIssuer = true, ValidateAudience = true, ValidAudience = o.ClientId, ValidateLifetime = true, RequireSignedTokens = true, ValidateIssuerSigningKey = true };
        o.Events.OnRemoteFailure = ctx => { ctx.HandleResponse(); ctx.Response.StatusCode = 401; return ctx.Response.WriteAsync("Autenticación externa rechazada."); };
    });
}
b.Services.AddAuthorization(); b.Services.AddControllers(); b.Services.AddEndpointsApiExplorer(); b.Services.AddSwaggerGen();
foreach (var name in new[]{"Usuarios", "Notificaciones"}) b.Services.AddHttpClient(name, h => InternalAccess.Configure(h,c,name));
b.Services.AddScoped<IdentityFlows>();
var app = b.Build();
app.UseExceptionHandler(e => e.Run(async ctx => {ctx.Response.StatusCode=500; await ctx.Response.WriteAsJsonAsync(new {mensaje="Error interno."});}));
app.UseHttpsRedirection(); app.UseDefaultFiles(); app.UseStaticFiles(); app.UseAuthentication(); app.UseAuthorization();
if(app.Environment.IsDevelopment()){app.UseSwagger();app.UseSwaggerUI();}
app.MapControllers(); app.MapGet("/health", () => Results.Ok(new {status="ok"}));
using(var scope=app.Services.CreateScope()) {
    var db=scope.ServiceProvider.GetRequiredService<AuthDb>(); await db.Database.MigrateAsync();
    var roles=scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    foreach(var name in new[]{"Cliente","Administrador"}) if(!await roles.RoleExistsAsync(name)) {var r=await roles.CreateAsync(new IdentityRole(name));if(!r.Succeeded) throw new InvalidOperationException("No se pudo crear rol.");}
    await scope.ServiceProvider.GetRequiredService<IdentityFlows>().SeedAdmin();
}
await app.RunAsync();
