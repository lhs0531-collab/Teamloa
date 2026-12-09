-- 불타는 대지 진입 시험용 임시 @이동 명령 지우기 (add_map_m3burningplate.sql 이 넣은 '불대' 명령 8개)
-- mapmaster 의 맵 등록은 그대로 둔다. 서버를 다시 켜야 반영된다.

SET NAMES utf8;
START TRANSACTION;

DELETE FROM `gotocmd`
WHERE `GoName` IN ('불대1', '불대2', '불대3', '불대4', '불대입구', '불대성', '불대길드성', '불대대전당');

COMMIT;

-- 확인: 한 줄도 나오지 않아야 한다
SELECT `IDX`, `GoName`, `Map` FROM `gotocmd` WHERE `GoName` LIKE '불대%';
