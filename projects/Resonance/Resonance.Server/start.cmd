@echo off
setlocal
cd /d "%~dp0"
where node.exe >nul 2>nul || (echo Node.js 24 required on PATH & pause & exit /b 1)
node.exe server.mjs
if errorlevel 1 pause
