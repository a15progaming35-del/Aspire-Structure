@echo off
setlocal enabledelayedexpansion

set OUT=%~dp0out
if not exist "%OUT%" mkdir "%OUT%"

echo.
echo =========================================
echo  Building Draft1FG.asi  (DLSS-G Phase 1)
echo =========================================
echo.

REM ── Try MSVC (Visual Studio) ──────────────────────────────────────────────
set _VCVARS=
for %%V in (2022 2019 2017) do (
    for %%E in (Enterprise Professional Community BuildTools) do (
        if exist "C:\Program Files\Microsoft Visual Studio\%%V\%%E\VC\Auxiliary\Build\vcvars64.bat" (
            set _VCVARS=C:\Program Files\Microsoft Visual Studio\%%V\%%E\VC\Auxiliary\Build\vcvars64.bat
            goto :msvc_found
        )
        if exist "C:\Program Files (x86)\Microsoft Visual Studio\%%V\%%E\VC\Auxiliary\Build\vcvars64.bat" (
            set _VCVARS=C:\Program Files (x86)\Microsoft Visual Studio\%%V\%%E\VC\Auxiliary\Build\vcvars64.bat
            goto :msvc_found
        )
    )
)
goto :try_mingw

:msvc_found
echo [INFO] Found MSVC: !_VCVARS!
call "!_VCVARS!" >nul 2>&1

cl /LD /O2 /MT /W3 /nologo /EHsc ^
   "%~dp0Draft1FG.cpp" ^
   /link /NODEFAULTLIB:MSVCRTD ^
   dxgi.lib d3d11.lib kernel32.lib user32.lib ^
   /OUT:"%OUT%\Draft1FG.asi"

if %ERRORLEVEL% EQU 0 ( echo [OK] MSVC build succeeded. & goto :success )
echo [WARN] MSVC build failed, trying MinGW...

:try_mingw
set GPP=
for %%P in (
    "C:\msys64\ucrt64\bin\g++.exe"
    "C:\msys64\mingw64\bin\g++.exe"
    "C:\msys64\clang64\bin\clang++.exe"
    "C:\mingw64\bin\g++.exe"
    "C:\mingw32\bin\g++.exe"
    "C:\Program Files\Git\mingw64\bin\g++.exe"
    "C:\Program Files (x86)\Git\mingw64\bin\g++.exe"
) do (
    if exist %%P ( set GPP=%%~P & goto :do_mingw )
)
where g++    >nul 2>&1 && ( set GPP=g++    & goto :do_mingw )
where clang++ >nul 2>&1 && ( set GPP=clang++ & goto :do_mingw )

echo [ERROR] No C++ compiler found.
echo         Options:
echo           1. Install Visual Studio 2019/2022 with "Desktop development with C++"
echo           2. Install MSYS2 from https://www.msys2.org/ then run:
echo              pacman -S mingw-w64-ucrt-x86_64-gcc
echo           3. Git for Windows already includes MinGW at C:\Program Files\Git\mingw64\
exit /b 1

:do_mingw
echo [INFO] Using GCC/MinGW: %GPP%

REM ── Compile resource file ─────────────────────────────────────────────────
set WINDRES=%~dpGPP%windres.exe
for %%F in ("%GPP%") do set WINDRES=%%~dpFwindres.exe
"%WINDRES%" "%~dp0Draft1FG.rc" -o "%OUT%\Draft1FG_res.o" --output-format=coff
if %ERRORLEVEL% NEQ 0 (
    echo [WARN] windres failed, building without resource
    set RCOBJ=
) else (
    echo [OK] Resource compiled
    set RCOBJ=%OUT%\Draft1FG_res.o
)

"%GPP%" -shared -m64 -O2 -std=c++14 ^
    -o "%OUT%\Draft1FG.asi" "%~dp0Draft1FG.cpp" %RCOBJ% ^
    -ldxgi -ld3d11 ^
    -static-libgcc -static-libstdc++ ^
    -lkernel32 -luser32 -lole32

if %ERRORLEVEL% NEQ 0 (
    echo [ERROR] MinGW build failed.
    exit /b 1
)

:success
echo.
echo [OK] Draft1FG.asi  ->  %OUT%
endlocal
