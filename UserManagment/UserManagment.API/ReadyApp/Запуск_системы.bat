@echo off
chcp 65001 > nul
title МБОУ СОШ № 32 — Сервер управления пользователями
echo Запуск серверного модуля...
start "" "http://localhost:5197"
UserManagment.API.exe --urls "http://localhost:5197"
pause
