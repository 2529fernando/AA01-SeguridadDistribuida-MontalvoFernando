using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
[DbContext(typeof(NotificacionesDb))]
[Migration("20261130000100_Initial")]
public class Initial : Migration {
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(@"CREATE TABLE [EnviosCorreo] ([Id] bigint IDENTITY PRIMARY KEY,[Destinatario] nvarchar(254) NOT NULL,[Estado] nvarchar(20) NOT NULL,[FechaUtc] datetime2 NOT NULL);");
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(@"DROP TABLE EnviosCorreo;");
}