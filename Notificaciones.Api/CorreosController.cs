using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Mail;
public class EnvioCorreo {
    public long Id {get;set;}
    [MaxLength(254)] public string Destinatario {get;set;}="";
    [MaxLength(20)] public string Estado {get;set;}="Pendiente";
    public DateTime FechaUtc {get;set;}=DateTime.UtcNow;
}
public class NotificacionesDb(DbContextOptions<NotificacionesDb> options):DbContext(options){public DbSet<EnvioCorreo> EnviosCorreo=>Set<EnvioCorreo>();}
public record CorreoDto([Required,EmailAddress,StringLength(254)] string Email,[Required,StringLength(150)] string Asunto,[Required,StringLength(8000)] string Mensaje);
[ApiController,Route("api/internal/correos")]
public class CorreosController(NotificacionesDb db,IConfiguration c,ILogger<CorreosController> log):ControllerBase {
    [HttpPost] public async Task<IActionResult> Send(CorreoDto dto){
        if(!InternalAccess.IsValid(Request,c))return Unauthorized();
        var record=new EnvioCorreo{Destinatario=dto.Email};db.EnviosCorreo.Add(record);await db.SaveChangesAsync();
        try{
            var user=c["Smtp:User"];var password=c["Smtp:Password"];var from=c["Smtp:From"];
            if(string.IsNullOrWhiteSpace(user)||string.IsNullOrWhiteSpace(password)||string.IsNullOrWhiteSpace(from))throw new InvalidOperationException();
            using var smtp=new SmtpClient(c["Smtp:Host"],c.GetValue("Smtp:Port",587)){EnableSsl=true,UseDefaultCredentials=false,Credentials=new NetworkCredential(user,password)};
            using var msg=new MailMessage(from,dto.Email,dto.Asunto,dto.Mensaje){IsBodyHtml=false};
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(4));await smtp.SendMailAsync(msg,timeout.Token);record.Estado="Enviado";
        }catch(Exception ex) when(ex is SmtpException or InvalidOperationException or ArgumentException or FormatException or OperationCanceledException){record.Estado="Fallido";log.LogWarning("Fallo SMTP para envío {Id}.",record.Id);}
        await db.SaveChangesAsync();return record.Estado=="Enviado"?Ok(new{id=record.Id,estado=record.Estado}):StatusCode(503,new{id=record.Id,estado=record.Estado});
    }
}
