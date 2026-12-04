-- 길드 대항전: 공통 부분 DB 등록
-- 대상: mapmaster(대기실 맵 1장, 길드사냥터 맵 1장, 대항전장 맵 1장), gotocmd(@이동 대항전 1줄)
-- 기존 큰대전장은 건드리지 않는다. 같은 맵 파일을 다른 이름으로 한 번 더 등록한다.
-- 여러 번 실행해도 중복으로 들어가지 않는다. 적용 후 서버를 재시작해야 반영된다.

-- 1. 대기실: 큰대전장 맵 파일의 복사본. 영혼의마을(VilgNum 0)에만, 피케이 불가(isPK 0)
SET @idx := (SELECT MAX(`IDX`) FROM `mapmaster`);
INSERT INTO `mapmaster` (`IDX`, `VilgNum`, `MAPNAME`, `FILENAME`, `Fog`, `Sound`, `LimitLevel`, `isPK`, `isOpen`, `WorldTime`, `isLegend`, `DC_YN`)
SELECT @idx + 1, 0, '대항전대기실', src.`FILENAME`, src.`Fog`, src.`Sound`, 0, 0, 'TRUE', src.`WorldTime`, src.`isLegend`, src.`DC_YN`
FROM (SELECT * FROM `mapmaster` WHERE `MAPNAME` = '큰대전장' ORDER BY `IDX` LIMIT 1) src
WHERE NOT EXISTS (SELECT 1 FROM (SELECT `MAPNAME` FROM `mapmaster`) m WHERE m.`MAPNAME` = '대항전대기실');

-- 2. @이동 대항전: 영혼의마을에서만. 대기실이 열려 있는지는 서버가 확인한다.
INSERT INTO `gotocmd` (`VilgNum`, `GoName`, `Map`, `LocX`, `LocY`)
SELECT 0, '대항전', '대항전대기실', 18, 18 FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM (SELECT `VilgNum`, `GoName` FROM `gotocmd`) g WHERE g.`VilgNum` = 0 AND g.`GoName` = '대항전');

-- 3. 길드사냥터(우승 상품): 지구라트 4층 맵 파일의 복사본. 영혼의마을(VilgNum 0)에만.
--    레벨 제한 없음. 가디언(7승 사냥터)처럼 만렙도 경험치를 얻는 맵(isLegend TRUE)으로 둔다.
--    입장은 @길드사냥터 명령어뿐이라 gotocmd에는 넣지 않는다.
SET @idx := (SELECT MAX(`IDX`) FROM `mapmaster`);
INSERT INTO `mapmaster` (`IDX`, `VilgNum`, `MAPNAME`, `FILENAME`, `Fog`, `Sound`, `LimitLevel`, `isPK`, `isOpen`, `WorldTime`, `isLegend`, `DC_YN`)
SELECT @idx + 1, 0, '길드사냥터', src.`FILENAME`, src.`Fog`, src.`Sound`, 0, src.`isPK`, 'TRUE', 'TRUE', 'TRUE', src.`DC_YN`
FROM (SELECT * FROM `mapmaster` WHERE `MAPNAME` = '지구라트4' ORDER BY `IDX` LIMIT 1) src
WHERE NOT EXISTS (SELECT 1 FROM (SELECT `MAPNAME` FROM `mapmaster`) m WHERE m.`MAPNAME` = '길드사냥터');

-- 4. 대항전장(드래곤 쟁탈): 아이템마을 맵 파일의 복사본. 영혼의마을(VilgNum 0)에만.
--    맵 특성은 대전장과 같다(isPK 1: 피케이 가능, 피케이 수치 오르지 않음).
--    포탈·표지판·몬스터는 맵 이름에 붙어 있어 따라오지 않는다. 들어가는 이동 명령어도 없다(개전할 때 서버가 옮긴다).
SET @idx := (SELECT MAX(`IDX`) FROM `mapmaster`);
INSERT INTO `mapmaster` (`IDX`, `VilgNum`, `MAPNAME`, `FILENAME`, `Fog`, `Sound`, `LimitLevel`, `isPK`, `isOpen`, `WorldTime`, `isLegend`, `DC_YN`)
SELECT @idx + 1, 0, '대항전장', src.`FILENAME`, src.`Fog`, src.`Sound`, 0, 1, 'TRUE', src.`WorldTime`, 'FALSE', src.`DC_YN`
FROM (SELECT * FROM `mapmaster` WHERE `FILENAME` = 'ivillage.map' ORDER BY `IDX` LIMIT 1) src
WHERE NOT EXISTS (SELECT 1 FROM (SELECT `MAPNAME` FROM `mapmaster`) m WHERE m.`MAPNAME` = '대항전장');

-- 확인
SELECT 'mapmaster' AS tbl, `IDX`, `VilgNum`, `MAPNAME`, `FILENAME`, `isPK`, `isOpen` FROM `mapmaster` WHERE `MAPNAME` IN ('큰대전장', '대항전대기실', '지구라트4', '가디언', '길드사냥터', '대전장', '대항전장') OR `FILENAME` = 'ivillage.map';
SELECT 'gotocmd' AS tbl, `VilgNum`, `GoName`, `Map`, `LocX`, `LocY` FROM `gotocmd` WHERE `GoName` IN ('큰대전장', '대항전');
