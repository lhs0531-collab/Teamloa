@echo off
setlocal

rem 포에버 '불타는 대지' DB 등록 원복 실행 파일. 서버를 끈 상태에서 실행할 것.
rem
rem 방법 1) 더블클릭: add_map_m3burningplate.sql 이 넣은 행만 지운다 (임시 @이동 8개 + 맵 8장).
rem          그 뒤에 바뀐 다른 DB 내용은 그대로 둔다.
rem          rollback_m3burningplate_run.bat [DB이름] [계정]
rem 방법 2) 백업 파일(backup_before_m3burningplate_add_*.sql)을 이 파일 위에 끌어다 놓기:
rem          mapmaster, gotocmd 두 테이블 전체를 그 백업 시점으로 되돌린다.
rem          (백업 뒤에 두 테이블에 생긴 다른 변경도 함께 사라진다)
rem          rollback_m3burningplate_run.bat 백업파일.sql [DB이름] [계정]
rem 어느 방법이든 실행 전에 지금 상태를 한 번 더 백업한다. 서버 코드는 git 으로 따로 되돌린다.

set "MODE=delete"
set "RESTORE_FILE="
if /i "%~x1"==".sql" (
    set "MODE=restore"
    set "RESTORE_FILE=%~f1"
    shift
)

set "DB_NAME=%~1"
if "%DB_NAME%"=="" set "DB_NAME=lastking"
set "DB_USER=%~2"
if "%DB_USER%"=="" set "DB_USER=root"

if "%MODE%"=="restore" (
    set "SQL_FILE=%RESTORE_FILE%"
) else (
    set "SQL_FILE=%~dp0rollback_map_m3burningplate.sql"
)
if not exist "%SQL_FILE%" (
    echo [오류] SQL 파일이 없습니다: %SQL_FILE%
    goto :fail
)
if "%MODE%"=="restore" (
    findstr /c:"CREATE TABLE `mapmaster`" "%SQL_FILE%" >nul || (
        echo [오류] mapmaster 백업이 들어 있는 파일이 아닙니다: %SQL_FILE%
        echo        backup_before_m3burningplate_add_*.sql 파일을 끌어다 놓으세요.
        goto :fail
    )
)

rem mysql 실행 파일 찾기: PATH, 그다음 기본 설치 폴더
set "MYSQL_DIR="
for /f "delims=" %%p in ('where mysql.exe 2^>nul') do if not defined MYSQL_DIR set "MYSQL_DIR=%%~dpp"
if not defined MYSQL_DIR for /d %%d in ("%ProgramFiles%\MySQL\MySQL Server*" "%ProgramFiles%\MariaDB*" "%ProgramFiles(x86)%\MySQL\MySQL Server*") do if exist "%%~d\bin\mysql.exe" set "MYSQL_DIR=%%~d\bin\"
if not defined MYSQL_DIR (
    echo [오류] mysql.exe 를 찾지 못했습니다. MySQL 의 bin 폴더를 PATH 에 추가한 뒤 다시 실행하세요.
    goto :fail
)

for /f %%t in ('powershell -NoProfile -Command "Get-Date -Format yyyyMMdd_HHmmss"') do set "TS=%%t"
set "BACKUP_FILE=%~dp0backup_before_m3burningplate_rollback_%TS%.sql"

if "%MODE%"=="restore" (
    echo 작업    : 백업 파일로 mapmaster, gotocmd 테이블 전체 되돌리기
) else (
    echo 작업    : 불타는 대지 맵 8장과 임시 @이동 8개만 지우기
)
echo DB      : %DB_NAME%  (계정 %DB_USER%)
echo SQL     : %SQL_FILE%
echo 백업    : %BACKUP_FILE%
echo.
echo 게임 서버를 끈 상태인지 확인하세요. 비밀번호는 백업과 실행에서 한 번씩, 두 번 묻습니다.
pause

echo.
echo [1/2] 지금 상태 백업 중... (mapmaster, gotocmd)
"%MYSQL_DIR%mysqldump.exe" -u %DB_USER% -p --default-character-set=utf8 --result-file="%BACKUP_FILE%" %DB_NAME% mapmaster gotocmd
if errorlevel 1 (
    echo [오류] 백업에 실패했습니다. 원복은 하지 않았습니다.
    goto :fail
)

echo.
echo [2/2] 원복 중...
"%MYSQL_DIR%mysql.exe" -u %DB_USER% -p --default-character-set=utf8 --table %DB_NAME% < "%SQL_FILE%"
if errorlevel 1 (
    echo [오류] 원복에 실패했습니다.
    echo        원복 직전 상태는 여기에 있습니다: %BACKUP_FILE%
    goto :fail
)

echo.
echo 완료했습니다.
if "%MODE%"=="restore" (
    echo   mapmaster, gotocmd 가 백업 시점으로 돌아갔습니다.
) else (
    echo   확인: 첫 번째 표가 나오지 않아야 합니다. 포탈 표가 나오면 그 포탈은 직접 지우세요.
)
echo   서버 코드^(Map2.cs, Packets.cs^)는 git 으로 따로 되돌리세요.
echo.
pause
exit /b 0

:fail
echo.
pause
exit /b 1
