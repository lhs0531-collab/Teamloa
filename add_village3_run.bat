@echo off
setlocal

rem 신비의땅(3번 마을) DB 데이터 추가 실행 파일.
rem 같은 폴더의 add_village3_*.sql 을 백업 후 실행한다. 서버를 끈 상태에서 실행할 것.
rem 사용법: 더블클릭, 또는  add_village3_run.bat [DB이름] [계정]

set "DB_NAME=%~1"
if "%DB_NAME%"=="" set "DB_NAME=lastking"
set "DB_USER=%~2"
if "%DB_USER%"=="" set "DB_USER=root"

set "SQL_FILE="
for %%f in ("%~dp0add_village3_*.sql") do set "SQL_FILE=%%~ff"
if "%SQL_FILE%"=="" (
    echo [오류] 이 파일과 같은 폴더에 add_village3_*.sql 이 없습니다.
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
set "BACKUP_FILE=%~dp0backup_before_village3_%TS%.sql"

echo DB      : %DB_NAME%  (계정 %DB_USER%)
echo SQL     : %SQL_FILE%
echo 백업    : %BACKUP_FILE%
echo.
echo 게임 서버를 끈 상태인지 확인하세요. 비밀번호는 백업과 실행에서 한 번씩, 두 번 묻습니다.
pause

echo.
echo [1/2] 백업 중...
"%MYSQL_DIR%mysqldump.exe" -u %DB_USER% -p --default-character-set=utf8 --result-file="%BACKUP_FILE%" %DB_NAME% vilagemaster mapmaster gotocmd portalmaster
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
echo   확인 1: 마을 0, 1, 2, 3 의 행 수가 테이블별로 같아야 합니다.
echo   확인 2: 결과가 한 줄도 없어야 합니다. (표가 하나만 보이면 정상)
echo.
pause
exit /b 0

:fail
echo.
pause
exit /b 1
