using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
public class Perfil {
    [Key,MaxLength(450)] public string UsuarioId {get;set;}="";
    [MaxLength(120)] public string Nombre {get;set;}="";
    [MaxLength(254)] public string Email {get;set;}="";
    [MaxLength(30)] public string? Telefono {get;set;}
    [MaxLength(160)] public string? Ciudad {get;set;}
    public DateTime ActualizadoUtc {get;set;}=DateTime.UtcNow;
}
public class UsuariosDb(DbContextOptions<UsuariosDb> options):DbContext(options){public DbSet<Perfil> Perfiles=>Set<Perfil>();}
public record CreatePerfilDto([Required,StringLength(450)] string UsuarioId,[Required,StringLength(120,MinimumLength=2)] string Nombre,[Required,EmailAddress,StringLength(254)] string Email);
public record UpdatePerfilDto([Required,StringLength(120,MinimumLength=2)] string Nombre,[StringLength(30)] string? Telefono,[StringLength(160)] string? Ciudad);
