using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;
using Microsoft.AspNetCore.WebUtilities;
using System.Text;

[ApiController, ResponseCache(NoStore=true, Location=ResponseCacheLocation.None), Route("api/auth")]
public class AuthController(UserManager<AppUser> users, IdentityFlows flows, IConfiguration config) : ControllerBase
{
    [HttpPost("registro")]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        var user=new AppUser{UserName=dto.Email,Email=dto.Email,Enabled=false,ProfileReady=false};
        var r=await users.CreateAsync(user,dto.Password);
        if(!r.Succeeded)return BadRequest(new {mensaje="No se pudo registrar.",errores=r.Errors.Select(e=>e.Code)});
        if(!(await users.AddToRoleAsync(user,"Cliente")).Succeeded)return StatusCode(503,new {mensaje="Cuenta pendiente."});
        if(!await flows.Profile(user,dto.Nombre))return StatusCode(503,new {mensaje="Perfil no disponible; cuenta pendiente. Contacte a administración."});
        user.ProfileReady=true;user.Enabled=true;
        if(!(await users.UpdateAsync(user)).Succeeded)return StatusCode(503,new {mensaje="No se pudo habilitar la cuenta."});
        var sent=await flows.Notify(dto.Email,"Bienvenida","Su cuenta ha sido registrada correctamente.");
        return StatusCode(201,new {usuarioId=user.Id,rol="Cliente",notificacionEnviada=sent});
    }
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        var user=await users.FindByEmailAsync(dto.Email);
        if(user is null || !user.Enabled || !user.ProfileReady || await users.IsLockedOutAsync(user))return Unauthorized(new {mensaje="Credenciales inválidas o cuenta no disponible."});
        if(!await users.CheckPasswordAsync(user,dto.Password)){await users.AccessFailedAsync(user);return Unauthorized(new {mensaje="Credenciales inválidas o cuenta no disponible."});}
        await users.ResetAccessFailedCountAsync(user);return Ok(await flows.Token(user));
    }
    [HttpPost("recuperar")]
    public async Task<IActionResult> Forgot(ForgotDto dto)
    {
        var user=await users.FindByEmailAsync(dto.Email);
        if(user is not null && user.Enabled && user.ProfileReady && await users.HasPasswordAsync(user)){
            var token=WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(await users.GeneratePasswordResetTokenAsync(user)));
            var link=QueryHelpers.AddQueryString(config["PublicBaseUrl"]!.TrimEnd('/')+"/reset.html",new Dictionary<string,string?>{{"email",user.Email},{"token",token}});
            link=link.Replace("?","#");
            await flows.Notify(user.Email!, "Recuperación de contraseña",
                $"Abra este enlace en el equipo del laboratorio (vigencia 15 minutos).\n{link}");
        }
        return Ok(new {mensaje="Si la cuenta es elegible, recibirá instrucciones por correo."});
    }
    [HttpPost("restablecer")]
    public async Task<IActionResult> Reset(ResetDto dto)
    {
        var user=await users.FindByEmailAsync(dto.Email);
        if(user is null || !user.Enabled || !user.ProfileReady)return BadRequest(new {mensaje="Solicitud inválida o vencida."});
        string raw;try{raw=Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(dto.Token));}catch(FormatException){return BadRequest(new {mensaje="Solicitud inválida o vencida."});}catch(ArgumentException){return BadRequest(new {mensaje="Solicitud inválida o vencida."});}
        var r=await users.ResetPasswordAsync(user,raw,dto.Password);
        if(!r.Succeeded)return BadRequest(new {mensaje="Solicitud inválida, vencida o contraseña no válida."});
        await users.ResetAccessFailedCountAsync(user);await users.SetLockoutEndDateAsync(user,null);return Ok(new {mensaje="Contraseña actualizada."});
    }
    [Authorize,HttpPost("cambiar-password")]
    public async Task<IActionResult> Change(ChangeDto dto)
    {
        var user=await users.FindByIdAsync(User.FindFirstValue("sub")!);
        if(user is null)return Unauthorized();
        var r=await users.ChangePasswordAsync(user,dto.CurrentPassword,dto.Password);
        return r.Succeeded?Ok(new {mensaje="Contraseña actualizada."}):BadRequest(new {mensaje="Contraseña actual incorrecta o nueva contraseña inválida."});
    }
    [HttpGet("google")]
    public IActionResult GoogleStart()
    {
        if(string.IsNullOrWhiteSpace(config["Google:ClientId"])||string.IsNullOrWhiteSpace(config["Google:ClientSecret"]))return StatusCode(503,new {mensaje="Configure Google OAuth."});
        return Challenge(new AuthenticationProperties{RedirectUri="/api/auth/google/complete"},"Google");
    }
    [HttpGet("google/complete")]
    public async Task<IActionResult> GoogleComplete()
    {
        var result=await HttpContext.AuthenticateAsync("External");
        await HttpContext.SignOutAsync("External");
        var p=result.Principal;var sub=p?.FindFirstValue("sub");var email=p?.FindFirstValue("email");
        if(!result.Succeeded||string.IsNullOrWhiteSpace(sub)||string.IsNullOrWhiteSpace(email)||!string.Equals(p?.FindFirstValue("email_verified"),"true",StringComparison.OrdinalIgnoreCase))return Unauthorized(new {mensaje="Identidad externa inválida."});
        var user=await users.FindByLoginAsync("Google",sub);
        if(user is null){
            if(await users.FindByEmailAsync(email)!=null)return Conflict(new {mensaje="Cuenta existente; vinculación automática no permitida."});
            user=new AppUser{UserName=email,Email=email,EmailConfirmed=true,Enabled=false,ProfileReady=false};
            if(!(await users.CreateAsync(user)).Succeeded)return Conflict(new {mensaje="No se pudo crear la identidad."});
            if(!(await users.AddLoginAsync(user,new UserLoginInfo("Google",sub,"Google"))).Succeeded||!(await users.AddToRoleAsync(user,"Cliente")).Succeeded)return StatusCode(503,new {mensaje="Cuenta pendiente."});
            if(!await flows.Profile(user,p?.FindFirstValue("name")??email))return StatusCode(503,new {mensaje="Perfil no disponible; cuenta pendiente."});
            user.Enabled=true;user.ProfileReady=true;if(!(await users.UpdateAsync(user)).Succeeded)return StatusCode(503);
            await flows.Notify(email,"Bienvenida","Su cuenta Google fue registrada.");
        }
        if(!user.Enabled||!user.ProfileReady||await users.IsLockedOutAsync(user))return Unauthorized();
        Response.Headers.CacheControl="no-store";return Ok(await flows.Token(user));
    }
    [HttpPost("/api/internal/session")]
    public async Task<IActionResult> Session(SessionDto dto)
    {
        if(!InternalAccess.IsValid(Request,config))return Unauthorized();
        var u=await users.FindByIdAsync(dto.UsuarioId);
        return u!=null&&u.Enabled&&u.ProfileReady&&u.SecurityStamp==dto.Stamp?Ok():Unauthorized();
    }
}
