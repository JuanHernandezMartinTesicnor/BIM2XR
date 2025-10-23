@echo off
REM Build project for Linux x64

dotnet publish -c Release -r linux-x64 --self-contained -p:PublishSingleFile=true
