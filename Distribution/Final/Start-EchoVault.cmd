@echo off
rem Launch the complete package through the companion PowerShell script and keep logs in LocalAppData.
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File "%~dp0Start-EchoVault.ps1"
if errorlevel 1 pause
