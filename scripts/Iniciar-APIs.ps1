param([ValidateRange(5,300)][int]$EsperaSegundos = 60)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dotnet = (Get-Command dotnet -CommandType Application -ErrorAction Stop).Source
$runtimes = & $dotnet --list-runtimes
if (-not ($runtimes -match '^Microsoft\.NETCore\.App 8\.') -or -not ($runtimes -match '^Microsoft\.AspNetCore\.App 8\.')) {
    throw 'Faltan los runtimes de .NET 8 o ASP.NET Core 8. Instale el SDK 8 x64 antes de iniciar.'
}
$ports = [ordered]@{'Usuarios.Api'=7102; 'Notificaciones.Api'=7103; 'Auth.Api'=7101}
$processes = @{}
$logDir = Join-Path ([IO.Path]::GetTempPath()) ('AA01-' + [guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($logDir)

function Start-Api($project) {
    $dir = Join-Path $root $project
    $dll = "bin/Debug/net8.0/$project.dll"
    if (-not (Test-Path -LiteralPath (Join-Path $dir $dll))) { throw "Compile la solucion en Debug. Falta $dll." }
    $port = $ports[$project]
    $urls = "https://localhost:$port;http://localhost:$($port-2000)"
    $processes[$project] = Start-Process -FilePath $dotnet -ArgumentList @($dll,'--urls',$urls) -WorkingDirectory $dir -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $logDir "$project.out.log") -RedirectStandardError (Join-Path $logDir "$project.err.log")
}
function Wait-Api($project) {
    $limit = [DateTime]::UtcNow.AddSeconds($EsperaSegundos)
    $url = "https://localhost:$($ports[$project])/health"
    do {
        if ($processes[$project].HasExited) { throw "$project termino con codigo $($processes[$project].ExitCode). Registros en $logDir." }
        try { $health = Invoke-RestMethod -Uri $url -TimeoutSec 2 -ErrorAction Stop }
        catch { $health = $null }
        if ($health.status -eq 'ok') { return }
        Start-Sleep -Milliseconds 300
    } while ([DateTime]::UtcNow -lt $limit)
    throw "$project no respondio en $url. Revise el certificado HTTPS y los registros en $logDir."
}

$previousEnv = $env:ASPNETCORE_ENVIRONMENT
try {
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    Start-Api 'Usuarios.Api'
    Start-Api 'Notificaciones.Api'
    Wait-Api 'Usuarios.Api'
    Wait-Api 'Notificaciones.Api'
    Start-Api 'Auth.Api'
    foreach ($project in $ports.Keys) { Wait-Api $project }
    foreach ($project in $ports.Keys) { Write-Host "$project PID $($processes[$project].Id) https://localhost:$($ports[$project])/health" }
    Write-Host "Registros en $logDir"
} catch {
    foreach ($process in $processes.Values) { if (-not $process.HasExited) { $process.Kill(); $process.WaitForExit() } }
    throw
} finally {
    $env:ASPNETCORE_ENVIRONMENT = $previousEnv
}
