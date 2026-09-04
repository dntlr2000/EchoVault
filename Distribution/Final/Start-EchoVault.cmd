@echo off
rem Launch the complete package through the companion PowerShell script so logs and temporary files stay on E:.
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File "%~dp0Start-EchoVault.ps1"
if errorlevel 1 pause
