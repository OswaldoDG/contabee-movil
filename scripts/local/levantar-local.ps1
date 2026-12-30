# Levanta el back en esta PC y conecta el celular a él. Guía: docs/guias/celular-con-back-local.md
# Uso: powershell -ep Bypass -File scripts\local\levantar-local.ps1 [-SinCompilar] [-SoloCelular]
# No toca secretos ni la app: AMBIENTE_ACTIVO se cambia a mano.
param(
    [switch]$SinCompilar,   # salta el dotnet build
    [switch]$SoloCelular    # el back ya corre: solo conecta el celular y revisa los servicios
)

$ErrorActionPreference = 'Stop'
$back = Join-Path $PSScriptRoot '..\..\..\contabee-transcript-backend'
$adb = 'C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe'
if (Get-Command adb -ErrorAction SilentlyContinue) { $adb = 'adb' }
$pods = [ordered]@{
    7001 = 'src/pods/identity/contabee.api.identity'
    8002 = 'src/pods/crm/contabee.api.crm'
    8004 = 'src/pods/transcript/contabee.api.transcript'
    8006 = 'src/pods/ecommerce/generic.ecommerce.api'
}

if (-not $SoloCelular) {
    $back = (Resolve-Path $back).Path

    foreach ($base in @{ 3306 = 'MySQL'; 8081 = 'el emulador de Cosmos' }.GetEnumerator()) {
        if (-not (Get-NetTCPConnection -State Listen -LocalPort $base.Key -ErrorAction SilentlyContinue)) {
            throw "Falta encender $($base.Value) (puerto $($base.Key))."
        }
    }
    foreach ($puerto in $pods.Keys) {
        if (Get-NetTCPConnection -State Listen -LocalPort $puerto -ErrorAction SilentlyContinue) {
            throw "El puerto $puerto ya está en uso. Si el back ya corre, usa -SoloCelular."
        }
    }

    # Uno por uno: en paralelo chocan por archivos bloqueados.
    if (-not $SinCompilar) {
        foreach ($p in $pods.Values) {
            Write-Host "Compilando $p..."
            dotnet build "$back/$p" -v q -nologo
            if ($LASTEXITCODE -ne 0) { throw "Falló la compilación de $p. ¿Visual Studio lo está depurando?" }
        }
    }

    foreach ($p in $pods.Values) {
        Start-Process powershell -ArgumentList '-NoExit', '-Command',
            "`$host.UI.RawUI.WindowTitle='$p'; Set-Location '$back'; dotnet run --no-build --project $p --launch-profile https"
    }
    Write-Host "Se abrió una ventana por servicio. Espera 'Now listening on' en cada una y corre este script con -SoloCelular."
}

# localhost del celular pasa a ser esta PC.
if (& $adb devices | Select-String "`tdevice$") {
    foreach ($puerto in $pods.Keys) { & $adb reverse "tcp:$puerto" "tcp:$puerto" | Out-Null }
    Write-Host 'Puertos conectados al celular:'
    & $adb reverse --list
} else {
    Write-Host 'No hay celular conectado: conecta el cable y corre este script con -SoloCelular.'
}

if ($SoloCelular) {
    foreach ($puerto in $pods.Keys) {
        $codigo = & curl.exe -k -s -o NUL -m 10 -w '%{http_code}' "https://localhost:$puerto/health"
        Write-Host "$puerto $(if ($codigo -eq '200') { 'responde' } else { "NO responde ($codigo)" })"
    }
}
