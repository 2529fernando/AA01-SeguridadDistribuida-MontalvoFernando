using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
[ApiController,Route("api/perfiles"),Authorize]
public class PerfilesController(UsuariosDb db,IConfiguration config):ControllerBase {
    [HttpGet("me")] public async Task<IActionResult> Me()=>await Get(User.FindFirstValue("sub")!);
    [HttpGet("{id}")] public async Task<IActionResult> Get(string id){if(User.FindFirstValue("sub")!=id&&!User.IsInRole("Administrador"))return Forbid();var p=await db.Perfiles.FindAsync(id);return p==null?NotFound():Ok(p);}
    [HttpPut("me")] public async Task<IActionResult> Update(UpdatePerfilDto dto){var p=await db.Perfiles.FindAsync(User.FindFirstValue("sub")!);if(p==null)return NotFound();p.Nombre=dto.Nombre;p.Telefono=dto.Telefono;p.Ciudad=dto.Ciudad;p.ActualizadoUtc=DateTime.UtcNow;await db.SaveChangesAsync();return Ok(p);}
    [Authorize(Roles="Administrador"),HttpGet] public async Task<IActionResult> List()=>Ok(await db.Perfiles.AsNoTracking().OrderBy(x=>x.Nombre).ToListAsync());
    [AllowAnonymous,HttpPost("/api/internal/perfiles")] public async Task<IActionResult> Create(CreatePerfilDto dto){if(!InternalAccess.IsValid(Request,config))return Unauthorized();var existing=await db.Perfiles.FindAsync(dto.UsuarioId);if(existing!=null)return string.Equals(existing.Email,dto.Email,StringComparison.OrdinalIgnoreCase)?Ok(existing):Conflict();var p=new Perfil{UsuarioId=dto.UsuarioId,Nombre=dto.Nombre,Email=dto.Email};db.Perfiles.Add(p);try{await db.SaveChangesAsync();}catch(DbUpdateException){return Conflict();}return StatusCode(201,p);}
}
