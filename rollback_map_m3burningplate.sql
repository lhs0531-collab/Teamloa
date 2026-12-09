-- 포에버 '불타는 대지' DB 등록 원복 (add_map_m3burningplate.sql 이 넣은 것만 지운다)
--
-- 지우는 것: gotocmd 의 임시 @이동 8개 ('불대'로 시작), mapmaster 의 맵 8장 (파일 이름 기준)
-- 그 밖의 행은 건드리지 않는다. 서버 코드(Map2.cs·Packets.cs)는 따로 되돌려야 한다 (git).
-- gotocmd 가 mapmaster 의 맵 이름을 참조하므로 gotocmd 를 먼저 지운다.
-- 이 맵을 가리키는 포탈(portalmaster)을 따로 만들었다면 그것도 지워야 한다 (외래키가 없어 자동으로 막히지 않는다).

SET NAMES utf8;
START TRANSACTION;

DELETE FROM `gotocmd`
WHERE `GoName` IN ('불대1', '불대2', '불대3', '불대4', '불대입구', '불대성', '불대길드성', '불대대전당')
   OR `Map` IN ('m3burningplate1', 'm3burningplate2', 'm3burningplate3', 'm3burningplate4',
                'm3burningplategate', 'm3castleburningplate', 'm3guildcastle', 'm3guildcastlegreathall');

DELETE FROM `mapmaster`
WHERE `FILENAME` IN ('m3burningplate1.map', 'm3burningplate2.map', 'm3burningplate3.map', 'm3burningplate4.map',
                     'm3burningplategate.map', 'm3castleburningplate.map', 'm3guildcastle.map', 'm3guildcastlegreathall.map');

COMMIT;

-- 확인: 표가 하나도 나오지 않아야 한다
SELECT 'mapmaster' AS tbl, `IDX`, `MAPNAME` AS name, `FILENAME` AS target FROM `mapmaster`
WHERE `FILENAME` IN ('m3burningplate1.map', 'm3burningplate2.map', 'm3burningplate3.map', 'm3burningplate4.map',
                     'm3burningplategate.map', 'm3castleburningplate.map', 'm3guildcastle.map', 'm3guildcastlegreathall.map')
UNION ALL
SELECT 'gotocmd', `IDX`, `GoName`, `Map` FROM `gotocmd` WHERE `GoName` LIKE '불대%';

-- 참고: 이 맵을 가리키는 포탈이 남아 있으면 여기 나온다 (직접 지울 것)
SELECT `IDX`, `VilgNum`, `From_MAP`, `To_MAP`, `DC_YN` FROM `portalmaster`
WHERE `From_MAP` IN ('m3burningplate1', 'm3burningplate2', 'm3burningplate3', 'm3burningplate4',
                     'm3burningplategate', 'm3castleburningplate', 'm3guildcastle', 'm3guildcastlegreathall')
   OR `To_MAP`   IN ('m3burningplate1', 'm3burningplate2', 'm3burningplate3', 'm3burningplate4',
                     'm3burningplategate', 'm3castleburningplate', 'm3guildcastle', 'm3guildcastlegreathall');
