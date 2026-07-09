@echo off
setlocal

:: VS2022 x64 environment
set "VCVARS=C:\Program Files\Microsoft Visual Studio\2022\Community\VC\Auxiliary\Build\vcvars64.bat"
if not exist "%VCVARS%" (
    echo ERROR: vcvars64.bat not found at %VCVARS%
    exit /b 1
)
call "%VCVARS%" >nul 2>&1

set "ROOT=%~dp0"
set "SRC=%ROOT%src"
set "INC=%ROOT%include"
set "OUT=%ROOT%bin"

if not exist "%OUT%" mkdir "%OUT%"

echo Building PanobticonCore.dll (x64, Release) ...

cl.exe /c /O2 /Ox /std:c++17 /EHsc /openmp ^
    /I"%INC%" ^
    /DNDEBUG /D_WINDLL /D_CRT_SECURE_NO_WARNINGS ^
    "%SRC%\Exports.cpp" ^
    /Fo"%OUT%\Exports.obj"

if %ERRORLEVEL% neq 0 (
    echo COMPILE FAILED
    exit /b %ERRORLEVEL%
)

link.exe /DLL /OUT:"%OUT%\PanobticonCore.dll" ^
    /MACHINE:X64 /NOLOGO ^
    "%OUT%\Exports.obj"

if %ERRORLEVEL% neq 0 (
    echo LINK FAILED
    exit /b %ERRORLEVEL%
)

echo.
echo BUILD OK: %OUT%\PanobticonCore.dll
dir "%OUT%\PanobticonCore.dll"
