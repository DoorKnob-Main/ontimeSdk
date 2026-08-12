@echo off
title M50 Biometric SDK & Port 5005 Test Suite Launcher
color 0A

echo =========================================================================
echo  Building & Launching M50 Biometric SDK Testing Software (Port 5005)
echo =========================================================================
echo.

set MSBUILD="C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe"

echo [1/3] Compiling C# SDK Native Utility (M50DeviceTester)...
%MSBUILD% M50DeviceTester\M50DeviceTester.csproj /p:Configuration=Debug /p:Platform=x64 /verbosity:minimal
if %ERRORLEVEL% NEQ 0 (
    echo [ERROR] MSBuild failed! Please check C# compiler.
    pause
    exit /b %ERRORLEVEL%
)

echo.
echo [2/3] Copying Native SDK DLLs (SBXPCDLL64.dll, SBPCCOMM64.dll, GEN_FONT64.dll)...
copy /Y "Sample_M50\C#_SBXPCDLL_Sample_BigUser\SBXPCDLLSampleCSharp\*.dll" "M50DeviceTester\bin\Debug\" > nul

echo.
echo [3/3] Launching Web Testing Dashboard on http://localhost:8080 ...
start http://localhost:8080

cd M50WebTester
node server.js
