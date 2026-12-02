using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Json;
using System.Security.Claims;
var b=WebApplication.CreateBuilder(args);var c=b.Configuration;InternalAccess.Validate(c); // Validar clave interna
b.Services.AddDbContext<UsuariosDb>(o=>o.UseSqlServer(c.GetConnectionString("Default")));
b.Services.AddHttpClient("Auth",h=>InternalAccess.Configure(h,c,"Auth"));
b.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o=>{
    o.MapInboundClaims=false;o.TokenValidationParameters=JwtSetup.Parameters(c);
    o.Events=new JwtBearerEvents{OnTokenValidated=async ctx=>{
        var id=ctx.Principal?.FindFirstValue("sub");var stamp=ctx.Principal?.FindFirstValue("stamp");
        if(string.IsNullOrEmpty(id)||string.IsNullOrEmpty(stamp)){ctx.Fail("Token inválido.");return;}
        try{using var r=await ctx.HttpContext.RequestServices.GetRequiredService<IHttpClientFactory>().CreateClient("Auth").PostAsJsonAsync("api/internal/session",new{usuarioId=id,stamp},ctx.HttpContext.RequestAborted);if(!r.IsSuccessStatusCode)ctx.Fail("Sesión revocada.");}
        catch(HttpRequestException){ctx.Fail("No se pudo validar la sesión.");}catch(TaskCanceledException){ctx.Fail("No se pudo validar la sesión.");}
    }};
});
b.Services.AddAuthorization();b.Services.AddControllers();b.Services.AddEndpointsApiExplorer();b.Services.AddSwaggerGen();
var app=b.Build();app.UseExceptionHandler(e=>e.Run(async ctx=>{ctx.Response.StatusCode=500;await ctx.Response.WriteAsJsonAsync(new{mensaje="Error interno."});}));app.UseHttpsRedirection();app.UseAuthentication();app.UseAuthorization();if(app.Environment.IsDevelopment()){app.UseSwagger();app.UseSwaggerUI();}app.MapControllers();app.MapGet("/health",()=>Results.Ok(new{status="ok"}));
using(var scope=app.Services.CreateScope())await scope.ServiceProvider.GetRequiredService<UsuariosDb>().Database.MigrateAsync();await app.RunAsync();
