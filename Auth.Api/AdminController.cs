using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;

[ApiController, Authorize(Roles="Administrador"), Route("api/admin/usuarios")]
public class AdminController(UserManager<AppUser> users, AuthDb db, IdentityFlows flows) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List() {
        var data=await users.Users.OrderBy(u=>u.Email).ToListAsync();
        var result=new List<object>();foreach(var u in data)result.Add(new {usuarioId=u.Id,u.Email,u.Enabled,u.ProfileReady,roles=await users.GetRolesAsync(u)});
        return Ok(result);
    }
    [HttpPut("{id}/rol")]
    public async Task<IActionResult> Role(string id,RoleDto dto) {
        if(dto.Role!="Cliente"&&dto.Role!="Administrador")return BadRequest(new {mensaje="Rol inválido."});
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var user=await users.FindByIdAsync(id);if(user is null)return NotFound();
        if(!user.ProfileReady)return Conflict(new {mensaje="Perfil pendiente."});
        var old=await users.GetRolesAsync(user);
        if(dto.Role!="Administrador"&&old.Contains("Administrador")&&user.Enabled&&(await users.GetUsersInRoleAsync("Administrador")).Count(u=>u.Enabled&&u.ProfileReady)<=1)return Conflict(new {mensaje="Debe conservarse un administrador activo."});
        var remove=await users.RemoveFromRolesAsync(user,old.Where(r=>r!=dto.Role));if(!remove.Succeeded)return Conflict();
        if(!old.Contains(dto.Role)&&!(await users.AddToRoleAsync(user,dto.Role)).Succeeded)return Conflict();
        if(!(await users.UpdateSecurityStampAsync(user)).Succeeded)return Conflict();
        await tx.CommitAsync();return Ok(new {mensaje="Rol actualizado; sesiones anteriores revocadas."});
    }
    [HttpPut("{id}/estado")]
    public async Task<IActionResult> State(string id,StateDto dto) {
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var user=await users.FindByIdAsync(id);if(user is null)return NotFound();
        if(dto.Enabled&&!user.ProfileReady)return Conflict(new {mensaje="Perfil pendiente."});
        if(!dto.Enabled&&user.Enabled&&await users.IsInRoleAsync(user,"Administrador")&&(await users.GetUsersInRoleAsync("Administrador")).Count(u=>u.Enabled&&u.ProfileReady)<=1)return Conflict(new {mensaje="Debe conservarse un administrador activo."});
        user.Enabled=dto.Enabled;if(!(await users.UpdateSecurityStampAsync(user)).Succeeded)return Conflict();
        await tx.CommitAsync();return Ok(new {mensaje="Estado actualizado; sesiones anteriores revocadas."});
    }
    [HttpPost("{id}/reparar-perfil")]
    public async Task<IActionResult> Repair(string id,RepairDto dto) {
        var u=await users.FindByIdAsync(id);if(u is null)return NotFound();if(u.ProfileReady)return Conflict();
        if(!(await users.GetRolesAsync(u)).Any()&&!(await users.AddToRoleAsync(u,"Cliente")).Succeeded)return Conflict();
        if(!await flows.Profile(u,dto.Nombre))return StatusCode(503,new {mensaje="Perfil no disponible."});
        u.ProfileReady=true;u.Enabled=false;if(!(await users.UpdateAsync(u)).Succeeded)return Conflict();
        return Ok(new {mensaje="Perfil recuperado; habilite la cuenta tras verificarla."});
    }
}
public record RepairDto([System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(120,MinimumLength=2)] string Nombre);
