extern alias auth;
extern alias usuarios;
extern alias correo;

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using AppUser = auth::AppUser;

var root = new DirectoryInfo(Directory.GetCurrentDirectory());
while (root != null && !File.Exists(Path.Combine(root.FullName, "SeguridadDistribuida.sln"))) root = root.Parent;
if (root == null) throw new DirectoryNotFoundException("Ejecute desde el proyecto AA01.");

var keys = new Dictionary<string, string?> {
    ["Jwt:Key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)),
    ["Internal:Key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48))
};
IConfigurationRoot Settings(string project) => new ConfigurationBuilder()
    .AddJsonFile(Path.Combine(root.FullName, project, "appsettings.json"))
    .AddInMemoryCollection(keys).Build();
var config = Settings("Auth.Api");
var usersConfig = Settings("Usuarios.Api");
var services = new ServiceCollection();
services.AddLogging();
services.AddDataProtection().UseEphemeralDataProtectionProvider();
services.AddAuthentication().AddCookie("External");
services.AddAuthorization();
services.AddDbContext<auth::AuthDb>();
services.AddIdentityCore<AppUser>().AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<auth::AuthDb>().AddDefaultTokenProviders().AddUserManager<TestUserManager>();
services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromMinutes(15));
await using var provider = services.BuildServiceProvider();
await using var scope = provider.CreateAsyncScope();
var sp = scope.ServiceProvider;
var users = sp.GetRequiredService<TestUserManager>();
var user = new AppUser { Id = Guid.NewGuid().ToString(), Email = "cliente@example.test", SecurityStamp = Guid.NewGuid().ToString(), Enabled = true, ProfileReady = true };
var admin = new AppUser { Id = Guid.NewGuid().ToString(), Email = "admin@example.test", SecurityStamp = Guid.NewGuid().ToString() };
users.Roles[user.Id] = "Cliente";
users.Roles[admin.Id] = "Administrador";
users.Accounts[user.Email] = user;
var factory = new TestClients(config);
var logs = new TestLog();
var flows = new auth::IdentityFlows(users, factory, config, logs);
var controller = new auth::AuthController(users, flows, config) {
    ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { RequestServices = sp } }
};
var count = 0;
void Check(string name, bool passed) {
    if (!passed) throw new InvalidOperationException($"FALLO {name}");
    Console.WriteLine($"OK {++count:00} {name}");
}
Console.WriteLine($"Runtime {Environment.Version}. Cuentas, roles, transporte y claves de prueba en memoria.");

const string password = "Ejemplo.Local!83";
user.PasswordHash = users.PasswordHasher.HashPassword(user, password);
bool Valid(object dto) => Validator.TryValidateObject(dto, new ValidationContext(dto), new List<ValidationResult>(), true);
Check("Registro acepta confirmacion identica", Valid(new auth::RegisterDto { Nombre="Cliente", Email=user.Email, Password=password, ConfirmPassword=password }));
Check("Registro rechaza confirmacion distinta", !Valid(new auth::RegisterDto { Nombre="Cliente", Email=user.Email, Password=password, ConfirmPassword="diferente" }));
Check("Restablecimiento rechaza confirmacion distinta", !Valid(new auth::ResetDto { Email=user.Email, Token="prueba", Password=password, ConfirmPassword="diferente" }));
Check("Cambio rechaza confirmacion distinta", !Valid(new auth::ChangeDto { CurrentPassword=password, Password=password, ConfirmPassword="diferente" }));
var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
bool missingStateRejected = false;
try { JsonSerializer.Deserialize<auth::StateDto>("{}", jsonOptions); }
catch (JsonException) { missingStateRejected = true; }
Check("Estado administrativo omitido se rechaza", missingStateRejected);
Check("Desactivacion explicita sigue admitida", JsonSerializer.Deserialize<auth::StateDto>("{\"enabled\":false}", jsonOptions) is { Enabled: false });

var reader = new JwtSecurityTokenHandler { MapInboundClaims = false };
async Task<string> Issue(AppUser account) => JsonSerializer.SerializeToElement(await flows.Token(account)).GetProperty("token").GetString()!;
var jwt = await Issue(user);
var clientClaims = reader.ValidateToken(jwt, usuarios::JwtSetup.Parameters(usersConfig), out _);
Check("JWT emitido por Auth pasa la validacion criptografica de Usuarios", clientClaims.FindFirst("sub")?.Value == user.Id && clientClaims.IsInRole("Cliente"));
Check("JWT del cliente pasa tambien la validacion de Auth", reader.ValidateToken(jwt, auth::JwtSetup.Parameters(config), out _).FindFirst("stamp")?.Value == user.SecurityStamp);
var adminClaims = reader.ValidateToken(await Issue(admin), auth::JwtSetup.Parameters(config), out _);
var role = typeof(auth::AdminController).GetCustomAttribute<AuthorizeAttribute>()!.Roles!;
var policy = new AuthorizationPolicyBuilder().RequireRole(role).Build();
var authorization = sp.GetRequiredService<IAuthorizationService>();
Check("Politica de AdminController deniega Cliente", !(await authorization.AuthorizeAsync(clientClaims, null, policy)).Succeeded);
Check("Politica de AdminController admite Administrador", (await authorization.AuthorizeAsync(adminClaims, null, policy)).Succeeded);
await using var profilesDb = new usuarios::UsuariosDb(new DbContextOptionsBuilder<usuarios::UsuariosDb>().Options);
var profiles = new usuarios::PerfilesController(profilesDb, usersConfig) {
    ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = clientClaims } }
};
Check("Perfil ajeno de un cliente devuelve Forbid", await profiles.Get(admin.Id) is ForbidResult);
config["Jwt:Minutes"] = "-1";
var expiredJwt = await Issue(user);
config["Jwt:Minutes"] = "15";
bool expired = false;
try { reader.ValidateToken(expiredJwt, usuarios::JwtSetup.Parameters(usersConfig), out _); }
catch (SecurityTokenExpiredException) { expired = true; }
Check("Usuarios rechaza un JWT firmado ya vencido", expired);

Check("Inicio Google sin credenciales devuelve 503", controller.GoogleStart() is ObjectResult { StatusCode: 503 });
Check("GoogleComplete sin cookie externa devuelve 401", await controller.GoogleComplete() is UnauthorizedObjectResult);
string? message = null;
factory.Responder = async (request, cancellation) => {
    using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellation));
    message = json.RootElement.GetProperty("mensaje").GetString();
    return new HttpResponseMessage(System.Net.HttpStatusCode.OK);
};
var forgot = await controller.Forgot(new auth::ForgotDto(user.Email));
Check("Recuperar devuelve la respuesta generica y solicita la notificacion", forgot is OkObjectResult && message != null);
var link = new Uri(message!.Split('\n').Last().Trim());
var fields = QueryHelpers.ParseQuery(link.Fragment.TrimStart('#'));
var encoded = fields["token"].ToString();
Check("El enlace de la aplicacion lleva email y token en el fragmento", link.GetLeftPart(UriPartial.Path) == config["PublicBaseUrl"] + "/reset.html" && link.Query == "" && fields["email"] == user.Email && encoded.Length > 0);
var purpose = UserManager<AppUser>.ResetPasswordTokenPurpose;
Task<bool> VerifyReset(string candidate) => users.VerifyUserTokenAsync(user, users.Options.Tokens.PasswordResetTokenProvider, purpose, candidate);
var restored = System.Text.Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(encoded));
Check("Identity valida el token de recuperacion tras codificarlo para el enlace", await VerifyReset(restored));
Check("Identity rechaza un token de recuperacion alterado", !await VerifyReset(restored + "!"));
var tokenOptions = sp.GetRequiredService<IOptions<DataProtectionTokenProviderOptions>>().Value;
tokenOptions.TokenLifespan = TimeSpan.Zero;
await Task.Delay(20);
Check("Identity rechaza un token con vigencia agotada (reducida solo en prueba)", !await VerifyReset(restored));
tokenOptions.TokenLifespan = TimeSpan.FromMinutes(15);
const string replacement = "Nueva.Clave!43";
var resetDto = new auth::ResetDto { Email = user.Email, Token = encoded, Password = replacement, ConfirmPassword = replacement };
var oldStamp = user.SecurityStamp;
Check("Restablecer aplica la nueva contrasena y cambia el sello", await controller.Reset(resetDto) is OkObjectResult && user.SecurityStamp != oldStamp);
Check("Restablecer rechaza el enlace ya usado", await controller.Reset(resetDto) is BadRequestObjectResult);
Check("Login rechaza la contrasena anterior", await controller.Login(new auth::LoginDto(user.Email, password)) is UnauthorizedObjectResult);
Check("Login acepta la contrasena nueva", await controller.Login(new auth::LoginDto(user.Email, replacement)) is OkObjectResult);
controller.HttpContext.User = reader.ValidateToken(await Issue(user), auth::JwtSetup.Parameters(config), out _);
var wrongCurrent = new auth::ChangeDto { CurrentPassword="Actual.Incorrecta!06", Password=password, ConfirmPassword=password };
Check("Cambio con clave actual incorrecta devuelve 400 y conserva la vigente",
    await controller.Change(wrongCurrent) is BadRequestObjectResult && await users.CheckPasswordAsync(user,replacement));

await using var mailDb = new correo::NotificacionesDb(new DbContextOptionsBuilder<correo::NotificacionesDb>().Options);
var mail = new correo::CorreosController(mailDb, config, NullLogger<correo::CorreosController>.Instance) {
    ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
};
Check("Notificaciones rechaza el envio sin clave antes de acceder a SQL o SMTP",
    await mail.Send(new correo::CorreoDto(user.Email, "Prueba", "Prueba local")) is UnauthorizedResult);
factory.Responder = (_, _) => throw new HttpRequestException("Dependencia de prueba sin conexion");
Check("Profile gestiona el fallo de comunicacion", !await flows.Profile(user, "Cliente") && logs.Contains("Usuarios.Api no disponible"));
Check("Notify gestiona el fallo de comunicacion", !await flows.Notify(user.Email,"Prueba","Local") && logs.Contains("Notificaciones.Api no disponible"));
var failedNotice = await controller.Forgot(new auth::ForgotDto(user.Email));
Check("Recuperar conserva la respuesta generica cuando falla Notificaciones",
    failedNotice is OkObjectResult failed && forgot is OkObjectResult accepted &&
    JsonSerializer.Serialize(failed.Value) == JsonSerializer.Serialize(accepted.Value));
factory.Responder = async (_, ct) => { await Task.Delay(Timeout.InfiniteTimeSpan, ct); return new HttpResponseMessage(); };
var timer = Stopwatch.StartNew();
var profileTask = flows.Profile(user,"Cliente");
var mailTask = flows.Notify(user.Email,"Prueba","Local");
await Task.WhenAll(profileTask,mailTask);
timer.Stop();
Check("Profile cancela por timeout y registra la causa", !profileTask.Result && logs.Contains("Timeout al crear perfil"));
Check("Notify cancela por timeout y registra la causa", !mailTask.Result && logs.Contains("Timeout de notificaci"));
Console.WriteLine($"Timeout configurado {config["Services:TimeoutSeconds"]} s. Tiempo medido {timer.Elapsed.TotalSeconds:F2} s.");

void CheckSql(DbContext db, string file, string table) {
    var script = db.GetService<IMigrator>().GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent)
        .ReplaceLineEndings("\n").TrimEnd() + "\n";
    var path = Path.Combine(root.FullName, "sql", file);
    if (args.Contains("--exportar-sql")) File.WriteAllText(path, script);
    var matches = File.Exists(path) && File.ReadAllText(path).ReplaceLineEndings("\n") == script;
    Check($"Script SQL de {file} coincide con la migracion idempotente de EF",
        matches && db.Database.GetMigrations().Contains("20261130000100_Initial") && script.Contains($"CREATE TABLE [{table}]") &&
        script.Contains("__EFMigrationsHistory") && script.Contains("IF NOT EXISTS"));
}
using var sqlAuth = new auth::AuthDb(new DbContextOptionsBuilder<auth::AuthDb>().UseSqlServer(config.GetConnectionString("Default")).Options);
using var sqlProfiles = new usuarios::UsuariosDb(new DbContextOptionsBuilder<usuarios::UsuariosDb>().UseSqlServer(usersConfig.GetConnectionString("Default")).Options);
using var sqlMail = new correo::NotificacionesDb(new DbContextOptionsBuilder<correo::NotificacionesDb>().UseSqlServer(Settings("Notificaciones.Api").GetConnectionString("Default")).Options);
CheckSql(sqlAuth, "AuthDb.sql", "AspNetUsers");
CheckSql(sqlProfiles, "UsuariosDb.sql", "Perfiles");
CheckSql(sqlMail, "NotificacionesDb.sql", "EnviosCorreo");
Console.WriteLine($"Total {count} comprobaciones.");

// Las operaciones de persistencia se sustituyen en esta prueba. Identity ejecuta
// el hash, la comprobación y renovación de credenciales sobre la cuenta en memoria.
sealed class TestUserManager(IUserStore<AppUser> store, IOptions<IdentityOptions> options, IPasswordHasher<AppUser> hasher,
    IEnumerable<IUserValidator<AppUser>> userValidators, IEnumerable<IPasswordValidator<AppUser>> passwordValidators,
    ILookupNormalizer normalizer, IdentityErrorDescriber errors, IServiceProvider services, ILogger<UserManager<AppUser>> logger)
    : UserManager<AppUser>(store, options, hasher, userValidators, passwordValidators, normalizer, errors, services, logger)
{
    public Dictionary<string,string> Roles { get; } = new();
    public Dictionary<string,AppUser> Accounts { get; } = new(StringComparer.OrdinalIgnoreCase);
    public override Task<AppUser?> FindByEmailAsync(string email) => Task.FromResult(Accounts.GetValueOrDefault(email));
    public override Task<AppUser?> FindByIdAsync(string id) => Task.FromResult(Accounts.Values.SingleOrDefault(u => u.Id == id));
    public override Task<IList<string>> GetRolesAsync(AppUser user) => Task.FromResult<IList<string>>(new[] { Roles[user.Id] });
    protected override Task<IdentityResult> UpdateUserAsync(AppUser user) => Task.FromResult(IdentityResult.Success);
}

sealed class TestClients(IConfiguration config) : IHttpClientFactory
{
    public Func<HttpRequestMessage,CancellationToken,Task<HttpResponseMessage>> Responder { get; set; } = (_, _) => throw new InvalidOperationException("Transporte no configurado.");
    public HttpClient CreateClient(string name) {
        var client = new HttpClient(new Handler(Responder));
        auth::InternalAccess.Configure(client, config, name);
        return client;
    }
    private sealed class Handler(Func<HttpRequestMessage,CancellationToken,Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellation) => responder(request,cancellation);
    }
}
sealed class TestLog : ILogger<auth::IdentityFlows>
{
    private readonly System.Collections.Concurrent.ConcurrentQueue<string> messages = new();
    public bool Contains(string text) => messages.Any(m => m.Contains(text, StringComparison.Ordinal));
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel level) => true;
    public void Log<TState>(LogLevel level, EventId id, TState state, Exception? exception, Func<TState,Exception?,string> formatter)
        => messages.Enqueue(formatter(state,exception));
}
