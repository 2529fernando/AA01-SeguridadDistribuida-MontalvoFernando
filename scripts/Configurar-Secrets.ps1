param([switch]$SinPreguntas, [string]$CorreoSmtp)
$ErrorActionPreference = 'Stop'
$OutputEncoding = New-Object System.Text.UTF8Encoding($false)
$root = Split-Path -Parent $PSScriptRoot
$projects = @('Auth.Api', 'Usuarios.Api', 'Notificaciones.Api')
$ids = @{}
$current = @{}
$changes = @{}

function Read-Secrets($project) {
    $output = & dotnet user-secrets list --id $ids[$project] --json 2>&1
    if ($LASTEXITCODE -ne 0) { throw "No se pudo leer User Secrets de $project. Compruebe el acceso al perfil de Windows." }
    $match = [regex]::Match(($output -join [Environment]::NewLine), '(?s)//BEGIN\s*(\{.*\})\s*//END')
    if (-not $match.Success) { throw "La CLI no devolvio el JSON de User Secrets para $project." }
    $obj = ConvertFrom-Json $match.Groups[1].Value
    $values = @{}
    foreach ($property in $obj.PSObject.Properties) { $values[$property.Name] = $property.Value }
    return $values
}

function New-Key {
    $bytes = New-Object byte[] 48
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes); return [Convert]::ToBase64String($bytes) }
    finally { $rng.Dispose() }
}

function Read-Private($message) {
    $secure = Read-Host $message -AsSecureString
    $ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    try { return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr); $secure.Dispose() }
}

function Set-Value($project, $name, $value) {
    if ($value -and $current[$project][$name] -cne $value) { $changes[$project][$name] = $value }
}

function Complete-SharedKey($name, $targets) {
    $key = $null
    foreach ($project in $targets) {
        $existing = $current[$project][$name]
        if (-not $existing) { continue }
        if ($existing.Length -lt 32) { throw "$name en $project es demasiado corta." }
        if ($key -and $key -cne $existing) { throw "$name difiere entre proyectos. Revise las claves existentes." }
        $key = $existing
    }
    if (-not $key) { $key = New-Key }
    foreach ($project in $targets) { Set-Value $project $name $key }
}

foreach ($project in $projects) {
    $spec = [xml](Get-Content -Raw -LiteralPath (Join-Path $root "$project/$project.csproj"))
    $ids[$project] = [string]$spec.Project.PropertyGroup.UserSecretsId
    $current[$project] = Read-Secrets $project
    $changes[$project] = @{}
}
Complete-SharedKey 'Internal:Key' $projects
Complete-SharedKey 'Jwt:Key' @('Auth.Api','Usuarios.Api')

if (-not $SinPreguntas) {
    Set-Value 'Auth.Api' 'Admin:Email' (Read-Host 'Correo del administrador inicial (Enter omite)')
    Set-Value 'Auth.Api' 'Admin:Password' (Read-Private 'Contrasena de administrador (Enter omite)')
    Set-Value 'Auth.Api' 'Google:ClientId' (Read-Host 'Google OAuth Client ID (Enter omite)')
    Set-Value 'Auth.Api' 'Google:ClientSecret' (Read-Private 'Google OAuth Client Secret (Enter omite)')
    if (-not $CorreoSmtp) { $CorreoSmtp = Read-Host 'Correo SMTP (Enter omite)' }
    $password = Read-Private 'Contrasena de aplicacion SMTP (Enter omite)'
    if ($password) {
        $hostSmtp = $current['Notificaciones.Api']['Smtp:Host']
        if (-not $hostSmtp) {
            $settings = Get-Content -Raw -LiteralPath (Join-Path $root 'Notificaciones.Api/appsettings.json') | ConvertFrom-Json
            $hostSmtp = $settings.Smtp.Host
        }
        if ($hostSmtp -eq 'smtp.gmail.com') {
            $password = $password -replace '\s', ''
            if ($password.Length -ne 16) { throw 'Gmail requiere una contrasena de aplicacion de 16 caracteres.' }
        }
        Set-Value 'Notificaciones.Api' 'Smtp:Password' $password
    }
}
Set-Value 'Notificaciones.Api' 'Smtp:User' $CorreoSmtp
Set-Value 'Notificaciones.Api' 'Smtp:From' $CorreoSmtp

foreach ($project in $projects) {
    if ($changes[$project].Count -eq 0) { continue }
    $changes[$project] | ConvertTo-Json -Compress | & dotnet user-secrets set --id $ids[$project] | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "No se pudieron guardar los valores de $project." }
    $saved = Read-Secrets $project
    foreach ($name in $changes[$project].Keys) {
        if ($saved[$name] -cne $changes[$project][$name]) { throw "No se pudo verificar $name en $project." }
    }
}
Write-Host 'Configuracion de User Secrets verificada para los tres proyectos.'
