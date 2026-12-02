using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Net.Http.Json;

public class IdentityFlows(UserManager<AppUser> users, IHttpClientFactory clients, IConfiguration config, ILogger<IdentityFlows> log)
{
    public async Task<bool> Profile(AppUser user, string nombre)
    {
        try {using var r = await clients.CreateClient("Usuarios").PostAsJsonAsync("api/internal/perfiles", new {usuarioId=user.Id,nombre,email=user.Email}); return r.IsSuccessStatusCode;}
        catch(TaskCanceledException){log.LogWarning("Timeout al crear perfil.");return false;}
        catch(HttpRequestException){log.LogWarning("Usuarios.Api no disponible.");return false;}
    }
    public async Task<bool> Notify(string email,string subject,string body)
    {
        try {using var r=await clients.CreateClient("Notificaciones").PostAsJsonAsync("api/internal/correos",new {email,asunto=subject,mensaje=body});if(!r.IsSuccessStatusCode)log.LogWarning("Notificación rechazada ({Status}).",(int)r.StatusCode);return r.IsSuccessStatusCode;}
        catch(TaskCanceledException){log.LogWarning("Timeout de notificación.");return false;}
        catch(HttpRequestException){log.LogWarning("Notificaciones.Api no disponible.");return false;}
    }
    public async Task<object> Token(AppUser user)
    {
        var roles=await users.GetRolesAsync(user);
        var claims=new List<Claim>{new("sub",user.Id),new("stamp",user.SecurityStamp!),new("jti",Guid.NewGuid().ToString()),new("email",user.Email!)};
        claims.AddRange(roles.Select(r=>new Claim("role",r)));
        var expires=DateTime.UtcNow.AddMinutes(config.GetValue("Jwt:Minutes",15));
        var token=new JwtSecurityToken(config["Jwt:Issuer"],config["Jwt:Audience"],claims,expires:expires,signingCredentials:new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!)),SecurityAlgorithms.HmacSha256));
        return new {token=new JwtSecurityTokenHandler().WriteToken(token),expiresUtc=expires,usuarioId=user.Id,roles};
    }
    public async Task SeedAdmin()
    {
        var email=config["Admin:Email"];var password=config["Admin:Password"];
        if(string.IsNullOrWhiteSpace(email)||string.IsNullOrWhiteSpace(password))return;
        // Solo crea un administrador inicial nuevo; nunca eleva una cuenta existente.
        if((await users.GetUsersInRoleAsync("Administrador")).Count>0)return;
        if(await users.FindByEmailAsync(email)!=null){log.LogWarning("El correo de seeding ya existe; no se eleva.");return;}
        var user=new AppUser{UserName=email,Email=email,Enabled=false,ProfileReady=false};
        var created=await users.CreateAsync(user,password); if(!created.Succeeded)throw new InvalidOperationException("Credenciales iniciales inválidas.");
        var role=await users.AddToRoleAsync(user,"Administrador");if(!role.Succeeded)throw new InvalidOperationException("No se pudo asignar rol inicial.");
        if(await Profile(user,"Administrador inicial")){user.Enabled=true;user.ProfileReady=true;if(!(await users.UpdateAsync(user)).Succeeded)throw new InvalidOperationException("No se pudo habilitar administrador.");}
        else {await users.DeleteAsync(user);log.LogWarning("Seeding pendiente: inicie Usuarios.Api primero y reinicie Auth.Api.");}
    }
}
