# Junta varias fotos de cel.py en una sola imagen, a la mitad de su tamaño.
# Uso: powershell -ep Bypass -File scripts\celular\junta.ps1 foto1,foto2,foto3
param([Parameter(Mandatory)][string]$Nombres)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$carpeta = Join-Path ([IO.Path]::GetTempPath()) 'contabee-fotos'
$fotos = $Nombres.Split(',') | ForEach-Object { [Drawing.Image]::FromFile((Join-Path $carpeta "$_.png")) }
$ancho = [int](($fotos | Measure-Object Width -Maximum).Maximum / 2)
$alto = [int](($fotos | Measure-Object Height -Maximum).Maximum / 2)
$hoja = New-Object Drawing.Bitmap ($ancho * @($fotos).Count), $alto
$g = [Drawing.Graphics]::FromImage($hoja)
$i = 0
foreach ($f in $fotos) { $g.DrawImage($f, $i * $ancho, 0, [int]($f.Width / 2), [int]($f.Height / 2)); $f.Dispose(); $i++ }
$salida = Join-Path $carpeta 'junta.png'
$hoja.Save($salida); $g.Dispose(); $hoja.Dispose()
$salida
