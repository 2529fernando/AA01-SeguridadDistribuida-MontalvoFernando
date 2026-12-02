param([string]$Instancia = '(localdb)\MSSQLLocalDB')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$sqlcmd = (Get-Command sqlcmd -CommandType Application -ErrorAction Stop).Source
$apps = @(
    @{Project='Auth.Api'; Database='AuthDB'; File='AuthDb.sql'; Table='AspNetUsers'},
    @{Project='Usuarios.Api'; Database='UsuariosDB'; File='UsuariosDb.sql'; Table='Perfiles'},
    @{Project='Notificaciones.Api'; Database='NotificacionesDB'; File='NotificacionesDb.sql'; Table='EnviosCorreo'}
)

function Invoke-Sql([string]$db, [string[]]$commands) {
    & $sqlcmd -S $Instancia -E -C -l 5 -t 60 -b -d $db @commands
    if ($LASTEXITCODE -ne 0) { throw "SQL Server no completo la operacion en $db ($Instancia)." }
}

Invoke-Sql 'master' @('-Q', 'SET NOCOUNT ON; SELECT SERVERPROPERTY(''InstanceName'') AS Instancia;')
foreach ($app in $apps) {
    $name = $app.Database
    $file = Join-Path $root ('sql/' + $app.File)
    if (-not (Test-Path -LiteralPath $file -PathType Leaf)) { throw "Falta $file." }
    Invoke-Sql 'master' @('-Q', "IF DB_ID(N'$name') IS NULL EXEC(N'CREATE DATABASE [$name]');")
    $guard = "IF OBJECT_ID(N'dbo.__EFMigrationsHistory',N'U') IS NULL AND EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped=0) THROW 51000, 'La base contiene tablas sin historial de migraciones.', 1;"
    Invoke-Sql $name @('-Q', $guard)
    Invoke-Sql $name @('-f','65001','-i',$file)
    $verify = "IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId=N'20261130000100_Initial') OR OBJECT_ID(N'dbo.$($app.Table)', N'U') IS NULL THROW 51001, 'No se pudo verificar el esquema.', 1;"
    Invoke-Sql $name @('-Q', $verify)
    Write-Host "$name verificada."
}

foreach ($app in $apps) {
    $project = $app.Project
    $spec = [xml](Get-Content -Raw -LiteralPath (Join-Path $root "$project/$project.csproj"))
    $id = [string]$spec.Project.PropertyGroup.UserSecretsId
    $connection = New-Object System.Data.Common.DbConnectionStringBuilder
    $connection['Data Source'] = $Instancia
    $connection['Initial Catalog'] = $app.Database
    $connection['Integrated Security'] = 'True'
    $connection['Encrypt'] = 'True'
    $connection['TrustServerCertificate'] = 'True'
    @{'ConnectionStrings:Default'=$connection.ConnectionString} | ConvertTo-Json -Compress |
        & dotnet user-secrets set --id $id | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Fallo al guardar la conexion de $project en User Secrets." }
}
Write-Host 'Tres bases verificadas y conexiones de desarrollo guardadas.'
