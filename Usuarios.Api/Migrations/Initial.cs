using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
[DbContext(typeof(UsuariosDb))]
[Migration("20261130000100_Initial")]
public class Initial : Migration {
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(@"CREATE TABLE [Perfiles] ([UsuarioId] nvarchar(450) NOT NULL PRIMARY KEY,[Nombre] nvarchar(120) NOT NULL,[Email] nvarchar(254) NOT NULL,[Telefono] nvarchar(30) NULL,[Ciudad] nvarchar(160) NULL,[ActualizadoUtc] datetime2 NOT NULL);");
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(@"DROP TABLE Perfiles;");
}