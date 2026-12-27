# Gera instalador\saida\Instalar-Descarrego-<versao>.msi
# O .NET vai junto: o outro computador nao precisa ter nada instalado.
$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot -Parent
$programa = Join-Path $PSScriptRoot 'obj\programa'
$saida = Join-Path $PSScriptRoot 'saida'

if (Test-Path $programa) { Remove-Item $programa -Recurse }

dotnet publish (Join-Path $raiz 'src\FotosCelular.App') -c Release -r win-x64 --self-contained true `
    -p:DebugType=none -p:SatelliteResourceLanguages=pt-BR -o $programa --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Falha ao publicar o programa.' }

dotnet build (Join-Path $PSScriptRoot 'Instalador.wixproj') -c Release "-p:PastaPrograma=$programa" -o $saida --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Falha ao gerar o instalador.' }

Get-ChildItem $saida -Recurse -Filter '*.msi' | Select-Object FullName, @{ n = 'MB'; e = { [Math]::Round($_.Length / 1MB, 1) } }
