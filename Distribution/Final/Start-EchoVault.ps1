[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$packageRoot = [IO.Path]::GetFullPath($PSScriptRoot)

# 최종 패키지의 실행 파일과 필수 상대 구조가 유지됐는지 확인합니다.
$executable = Join-Path $packageRoot 'EchoVault.exe'
if (-not (Test-Path -LiteralPath $executable -PathType Leaf) -or
    -not (Test-Path -LiteralPath (Join-Path $packageRoot 'EchoVault_Data') -PathType Container) -or
    -not (Test-Path -LiteralPath (Join-Path $packageRoot 'MonoBleedingEdge') -PathType Container)) {
    throw 'The executable or a required runtime folder is missing. Extract the complete ZIP again.'
}

# 수동 플레이의 Player 로그와 실행 영수증을 사용자 표준 로컬 데이터 폴더에 모읍니다.
$localAppData = [Environment]::GetFolderPath([Environment+SpecialFolder]::LocalApplicationData)
if ([string]::IsNullOrWhiteSpace($localAppData)) {
    throw 'The local application data folder could not be resolved.'
}
$runRoot = Join-Path (Join-Path $localAppData 'EchoVault\Logs') (Get-Date -Format 'yyyyMMdd_HHmmss_ffff')
New-Item -ItemType Directory -Path $runRoot -Force | Out-Null
$arguments = @(
    '-screen-fullscreen','0','-screen-width','1280','-screen-height','720',
    '-logFile',('"' + (Join-Path $runRoot 'Player.log') + '"'),
    '-perfTestResults',('"' + (Join-Path $runRoot 'performance.xml') + '"')
)

# 사람이 조작할 정상 창을 시작하고 자동 판정과 구분되는 실행 정보만 기록합니다.
$game = Start-Process -FilePath $executable -WorkingDirectory $packageRoot -ArgumentList $arguments -PassThru -WindowStyle Normal
[ordered]@{
    evidenceKind = 'MANUAL_LAUNCH_ONLY_NOT_VERIFICATION'
    processId = $game.Id
    executable = $executable
    executableSha256 = (Get-FileHash -LiteralPath $executable -Algorithm SHA256).Hash.ToLowerInvariant()
    startedAt = (Get-Date).ToString('o')
    logs = $runRoot
    arguments = $arguments
} | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $runRoot 'manual-launch.json') -Encoding utf8
Write-Output ('ECHO VAULT is open. Logs: ' + $runRoot)
