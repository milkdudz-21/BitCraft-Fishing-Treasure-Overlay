@echo off
cd /d "%~dp0"
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o publish
if errorlevel 1 (echo Build failed. & pause & exit /b 1)
echo Build complete: publish\BitCraftFishingTreasure.exe
pause
