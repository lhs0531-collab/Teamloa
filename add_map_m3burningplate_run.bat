@echo off
setlocal

rem 포에버 '불타는 대지' 맵 8장 DB 등록 + 진입 시험용 임시 @이동 실행 파일.
rem 같은 폴더의 add_map_m3burningplate.sql 을 백업 후 실행한다. 서버를 끈 상태에서 실행할 것.
rem 사용법: 더블클릭, 또는  add_map_m3burningplate_run.bat [DB이름] [계정]
rem 시험이 끝나 임시 @이동(불대1 등)만 지울 때:  add_map_m3burningplate_run.bat remove [DB이름] [계정]

set "MODE=add"
if /i "%~1"=="remove" (
    set "MODE=remove"
    shift
)

set "DB_NAME=%~1"
if "%DB_NAME%"=="" set "DB_NAME=lastking"
set "DB_USER=%~2"
if "%DB_USER%"=="" set "DB_USER=root"

if "%MODE%"=="remove" (
    set "SQL_FILE=%~dp0remove_m3burningplate_test_goto.sql"
) else (
    set "SQL_FILE=%~dp0add_map_m3burningplate.sql"
)
if not exist "%SQL_FILE%" (
    echo [오류] SQL 파일이 없습니다: %SQL_FILE%
    goto :fail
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
set "BACKUP_FILE=%~dp0backup_before_m3burningplate_%MODE%_%TS%.sql"

echo 작업    : %MODE%
echo DB      : %DB_NAME%  (계정 %DB_USER%)
echo SQL     : %SQL_FILE%
echo 백업    : %BACKUP_FILE%
echo.
echo 게임 서버를 끈 상태인지 확인하세요. 비밀번호는 백업과 실행에서 한 번씩, 두 번 묻습니다.
pause

echo.
echo [1/2] 백업 중... (mapmaster, gotocmd)
"%MYSQL_DIR%mysqldump.exe" -u %DB_USER% -p --default-character-set=utf8 --result-file="%BACKUP_FILE%" %DB_NAME% mapmaster gotocmd
if errorlevel 1 (
    echo [오류] 백업에 실패했습니다. SQL 은 실행하지 않았습니다.
    goto :fail
)

echo.
echo [2/2] SQL 실행 중...
"%MYSQL_DIR%mysql.exe" -u %DB_USER% -p --default-character-set=utf8 --table %DB_NAME% < "%SQL_FILE%"
if errorlevel 1 (
    echo [오류] SQL 실행에 실패했습니다. 트랜잭션이라 중간까지 들어간 데이터는 없습니다.
    echo        되돌려야 하면 백업 파일을 사용하세요: %BACKUP_FILE%
    goto :fail
)

echo.
echo 완료했습니다. 위 결과를 확인하세요.
if "%MODE%"=="remove" (
    echo   확인: 표가 나오지 않아야 합니다. ^(임시 @이동이 모두 지워짐^)
) else (
    echo   확인 1: mapmaster 표에 8줄 ^(m3burningplate1.map ~ m3guildcastlegreathall.map^)
    echo   확인 2: gotocmd 표에 8줄 ^(불대1 ~ 불대대전당^)
    echo   서버를 켠 뒤 게임에서  @이동 불대1  처럼 들어가 보세요.
)
echo.
pause
exit /b 0

:fail
echo.
pause
exit /b 1
