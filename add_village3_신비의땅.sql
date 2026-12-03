-- 신비의땅(마을 번호 3) DB 데이터 추가
--
-- 서버의 마을 번호는 Settings.VillageName 목록의 순서다. 신비의땅은 네 번째라서 3번이다.
-- 3번 마을 데이터가 없는 DB에만 필요하다. 이미 들어 있으면 각 구문이 아무것도 넣지 않는다(다시 실행해도 중복되지 않는다).
--
-- 영혼의마을(0번)의 마을 전용 데이터를 복사해 이름만 '신비의땅'으로 바꿔 넣는다.
-- 대상: vilagemaster, mapmaster(마을 맵 12장), gotocmd(@이동 명령), portalmaster(마을 포탈)
-- 몬스터 스폰은 서버 코드(SpawnerMonster)가 마을 수만큼 자동으로 만든다.
--
-- 순서: 1) DB 백업  2) 이 스크립트 실행  3) 맨 아래 확인 결과 점검  4) 서버 시작
-- 3번 마을 맵이 없는 채로 서버를 띄우면 콘솔에 "[오류] 3번 마을의 맵 ... 없습니다"가 찍히고 기동 중 멈춘다.

SET NAMES utf8;
START TRANSACTION;

-- 1. 마을 등록
--    template DB는 3번이 '창공의마을'로 들어 있다. 서버는 이 테이블의 이름을 읽지 않지만 헷갈리지 않게 맞춰 둔다.
INSERT INTO `vilagemaster` (`IDX`, `NAME`, `isOpen`)
SELECT 3, '신비의땅', 'FALSE' FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM (SELECT `IDX` FROM `vilagemaster`) v WHERE v.`IDX` = 3);

UPDATE `vilagemaster` SET `NAME` = '신비의땅' WHERE `IDX` = 3 AND `NAME` <> '신비의땅';

-- 2. 마을 맵 (IDX는 자동 증가가 아니라서 현재 최댓값 뒤로 이어 붙인다)
SET @idx := (SELECT MAX(`IDX`) FROM `mapmaster`);
INSERT INTO `mapmaster` (`IDX`, `VilgNum`, `MAPNAME`, `FILENAME`, `Fog`, `Sound`, `LimitLevel`, `isPK`, `isOpen`, `WorldTime`, `isLegend`, `DC_YN`)
SELECT (@idx := @idx + 1), 3, REPLACE(src.`MAPNAME`, '영혼의마을', '신비의땅'),
       src.`FILENAME`, src.`Fog`, src.`Sound`, src.`LimitLevel`, src.`isPK`, src.`isOpen`, src.`WorldTime`, src.`isLegend`, src.`DC_YN`
FROM (SELECT * FROM `mapmaster` WHERE `VilgNum` = 0 ORDER BY `IDX`) src
WHERE NOT EXISTS (SELECT 1 FROM (SELECT `VilgNum` FROM `mapmaster`) m WHERE m.`VilgNum` = 3);

-- 3. @이동 명령
INSERT INTO `gotocmd` (`VilgNum`, `GoName`, `Map`, `LocX`, `LocY`)
SELECT 3, src.`GoName`, REPLACE(src.`Map`, '영혼의마을', '신비의땅'), src.`LocX`, src.`LocY`
FROM (SELECT * FROM `gotocmd` WHERE `VilgNum` = 0 ORDER BY `IDX`) src
WHERE NOT EXISTS (SELECT 1 FROM (SELECT `VilgNum` FROM `gotocmd`) g WHERE g.`VilgNum` = 3);

-- 4. 마을 포탈 (0번 마을의 포탈을 켜짐/꺼짐 상태 그대로 복사한다. 서버는 DC_YN='FALSE'인 행만 읽는다)
INSERT INTO `portalmaster` (`VilgNum`, `From_MAP`, `From_LocX`, `From_LocY`, `To_MAP`, `To_LocX`, `To_LocY`, `DC_YN`)
SELECT 3, REPLACE(src.`From_MAP`, '영혼의마을', '신비의땅'), src.`From_LocX`, src.`From_LocY`,
       REPLACE(src.`To_MAP`, '영혼의마을', '신비의땅'), src.`To_LocX`, src.`To_LocY`, src.`DC_YN`
FROM (SELECT * FROM `portalmaster` WHERE `VilgNum` = 0 ORDER BY `IDX`) src
WHERE NOT EXISTS (SELECT 1 FROM (SELECT `VilgNum` FROM `portalmaster`) p WHERE p.`VilgNum` = 3);

COMMIT;

-- 확인 1: 네 마을의 행 수가 같아야 한다.
SELECT 'mapmaster' AS tbl, `VilgNum`, COUNT(*) AS cnt FROM `mapmaster` WHERE `VilgNum` IN (0, 1, 2, 3) GROUP BY `VilgNum`
UNION ALL
SELECT 'gotocmd', `VilgNum`, COUNT(*) FROM `gotocmd` WHERE `VilgNum` IN (0, 1, 2, 3) GROUP BY `VilgNum`
UNION ALL
SELECT 'portalmaster', `VilgNum`, COUNT(*) FROM `portalmaster` WHERE `VilgNum` IN (0, 1, 2, 3) AND `DC_YN` = 'FALSE' GROUP BY `VilgNum`;

-- 확인 2: 결과가 한 줄도 없어야 한다.
-- 줄이 나오면 3번 마을에 다른 이름(예: 창공의마을)의 데이터가 이미 들어 있던 것이다. 그 상태로는 서버가 뜨지 않으니 그 행들을 먼저 정리해야 한다.
SELECT 'mapmaster' AS tbl, `MAPNAME` AS name FROM `mapmaster` WHERE `VilgNum` = 3 AND `MAPNAME` NOT LIKE '신비의땅,%'
UNION ALL
SELECT 'gotocmd', `Map` FROM `gotocmd` WHERE `VilgNum` = 3 AND `Map` LIKE '%마을,%'
UNION ALL
SELECT 'portalmaster', `From_MAP` FROM `portalmaster` WHERE `VilgNum` = 3 AND (`From_MAP` LIKE '%마을,%' OR `To_MAP` LIKE '%마을,%');
