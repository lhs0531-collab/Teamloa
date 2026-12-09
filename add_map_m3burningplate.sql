-- 포에버 '불타는 대지' 맵 8장 DB 등록 (mapmaster) + 진입 시험용 임시 @이동 명령 (gotocmd)
--
-- 맵 뷰어(tools/MapViewer)의 '타일셋 포함 내보내기'로 만든 1편 형식 세트용이다.
-- 서버 코드(Map2.cs MapType.M3burningplate, Mapsizes1, 벽 판정 / Packets.cs LoadTile)와 함께 적용해야 한다.
-- 맵 파일은 서버 PC 바탕화면\LKDB\map, 타일·오브젝트·맵 파일은 클라이언트에 먼저 넣어 둘 것.
--
-- VilgNum -1 = 모든 마을에서 쓰는 맵. MAPNAME은 @이동·포탈에서 쓰는 이름이라 지금은 파일 이름과 같게 넣는다.
-- 이미 같은 파일 이름이나 맵 이름이 있으면 그 줄은 넣지 않는다 (다시 실행해도 중복되지 않는다).
-- Fog·Sound·LimitLevel·isPK 등은 기본값이다. 운영에 맞게 나중에 UPDATE 하면 된다.
--
-- 임시 @이동: '@이동 불대1' 처럼 쓴다. 이름이 모두 '불대'로 시작한다. 시험이 끝나면 remove_m3burningplate_test_goto.sql 로 지운다.
--   불대1~불대4 = m3burningplate1~4, 불대입구 = m3burningplategate, 불대성 = m3castleburningplate,
--   불대길드성 = m3guildcastle, 불대대전당 = m3guildcastlegreathall
--   도착 좌표는 맵에서 가장 넓게 이어진 땅의 가운데 근처로, 주변 3×3이 모두 지나갈 수 있는 칸이다 (서버가 ±1칸 흩뜨린다).
--
-- 순서: 1) DB 백업  2) 이 스크립트 실행  3) 맨 아래 확인 결과 점검  4) 서버 시작

SET NAMES utf8;
START TRANSACTION;

-- IDX는 자동 증가가 아니라서 현재 최댓값 뒤로 이어 붙인다 (넣지 않는 줄은 번호를 쓰지 않는다)
SET @idx := (SELECT MAX(`IDX`) FROM `mapmaster`);

INSERT INTO `mapmaster` (`IDX`, `VilgNum`, `MAPNAME`, `FILENAME`, `Fog`, `Sound`, `LimitLevel`, `isPK`, `isOpen`, `WorldTime`, `isLegend`, `DC_YN`)
SELECT (@idx := @idx + 1), -1, v.`MAPNAME`, v.`FILENAME`, '0', '1001', '0', '0', 'TRUE', 'TRUE', 'FALSE', 'FALSE'
FROM (
          SELECT 1 AS `ord`, 'm3burningplate1' AS `MAPNAME`, 'm3burningplate1.map' AS `FILENAME`
    UNION ALL SELECT 2, 'm3burningplate2', 'm3burningplate2.map'
    UNION ALL SELECT 3, 'm3burningplate3', 'm3burningplate3.map'
    UNION ALL SELECT 4, 'm3burningplate4', 'm3burningplate4.map'
    UNION ALL SELECT 5, 'm3burningplategate', 'm3burningplategate.map'
    UNION ALL SELECT 6, 'm3castleburningplate', 'm3castleburningplate.map'
    UNION ALL SELECT 7, 'm3guildcastle', 'm3guildcastle.map'
    UNION ALL SELECT 8, 'm3guildcastlegreathall', 'm3guildcastlegreathall.map'
) v
WHERE NOT EXISTS (SELECT 1 FROM (SELECT `FILENAME`, `MAPNAME` FROM `mapmaster`) m
                  WHERE m.`FILENAME` = v.`FILENAME` OR m.`MAPNAME` = v.`MAPNAME`)
ORDER BY v.`ord`;

-- 진입 시험용 임시 @이동 (서버는 이동 이름을 소문자로 비교한다. 이미 같은 이름이 있으면 넣지 않는다)
INSERT INTO `gotocmd` (`VilgNum`, `GoName`, `Map`, `LocX`, `LocY`)
SELECT -1, v.`GoName`, v.`Map`, v.`LocX`, v.`LocY`
FROM (
          SELECT 1 AS `ord`, '불대1' AS `GoName`, 'm3burningplate1' AS `Map`, 100 AS `LocX`, 100 AS `LocY`
    UNION ALL SELECT 2, '불대2', 'm3burningplate2', 99, 100
    UNION ALL SELECT 3, '불대3', 'm3burningplate3', 100, 102
    UNION ALL SELECT 4, '불대4', 'm3burningplate4', 100, 100
    UNION ALL SELECT 5, '불대입구', 'm3burningplategate', 40, 40
    UNION ALL SELECT 6, '불대성', 'm3castleburningplate', 80, 80
    UNION ALL SELECT 7, '불대길드성', 'm3guildcastle', 100, 124
    UNION ALL SELECT 8, '불대대전당', 'm3guildcastlegreathall', 60, 54
) v
WHERE NOT EXISTS (SELECT 1 FROM (SELECT `GoName` FROM `gotocmd`) g WHERE g.`GoName` = v.`GoName`)
ORDER BY v.`ord`;

COMMIT;

-- 확인: 8줄이 나와야 한다 (DC_YN = 'FALSE'인 줄만 서버가 읽는다)
SELECT `IDX`, `VilgNum`, `MAPNAME`, `FILENAME`, `Fog`, `Sound`, `LimitLevel`, `isPK`, `isOpen`, `DC_YN`
FROM `mapmaster`
WHERE `FILENAME` IN ('m3burningplate1.map', 'm3burningplate2.map', 'm3burningplate3.map', 'm3burningplate4.map',
                     'm3burningplategate.map', 'm3castleburningplate.map', 'm3guildcastle.map', 'm3guildcastlegreathall.map')
ORDER BY `IDX`;

-- 확인: 임시 @이동 8줄이 나와야 한다
SELECT `IDX`, `VilgNum`, `GoName`, `Map`, `LocX`, `LocY`
FROM `gotocmd`
WHERE `GoName` LIKE '불대%'
ORDER BY `IDX`;
