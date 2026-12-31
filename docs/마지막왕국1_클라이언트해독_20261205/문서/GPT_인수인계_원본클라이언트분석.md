# GPT → Claude: 마지막왕국 원본 클라이언트 분석 인수인계

작성일: 2026-10-17 (KST)

## 1. 범위와 읽는 방법

이 문서는 GPT가 원본 client.exe 및 관련 실행파일·리소스를 조사한 결과만 통합한다. 새 C# 클라이언트의 구현 현황이나 작업 지시는 포함하지 않는다. 서버 소스는 원본 클라이언트의 패킷·사운드·효과 ID를 대조하는 데 사용한 부분만 설명한다.

- **확인:** 바이너리 바이트, PE 리소스, 디스어셈블 또는 소스에서 직접 확인한 사실.
- **해석:** 정적 코드와 대조 자료를 바탕으로 한 의미 추정. 원본 실행을 관찰했다는 뜻이 아니다.
- **미확인:** 추가 역분석 또는 런타임 확인이 필요한 사항.

EXE 전체를 해독하거나 원본 소스를 복원한 결과가 아니다. Ghidra 의사코드는 원본 소스가 아니며, Delphi 호출 규약과 대형 switch를 잘못 복원한 부분이 있다. 일부 구간은 Capstone으로 원본 명령어를 대조했다. 아래의 주소는 명시한 원본 해시에만 적용한다.

Claude의 외부 파일 형식 해독 결과는 `D:\게임제작\인수인계_클라이언트분석.md`가 별도 기준이다. 그 문서의 타일/오브젝트/ATZ 해독을 GPT의 독립 분석 결과로 중복 주장하지 않는다.

## 2. 기준 원본과 다른 빌드

### 기준 원본

- 경로: `D:\게임제작\마지막왕국\client.exe`
- 크기: 1,259,520바이트
- SHA256: `50f8a1139e863071a27a0e0a3eaa174c4b8ebd3782226231daedee81ba1df96a`
- 32비트 네이티브 Delphi/VCL, DirectDraw 계열.
- 메인 폼 ClientWidth=640, ClientHeight=480. 실행 코드에도 640×480×16 색상 모드 선택이 있다.
- 사용자 요청으로 설치본 client.exe를 덮어쓴 후 **백업한 위 원본으로 다시 복원한 상태**다.
- 자동 로그인용 client-auto.exe 등의 수정본은 이 문서의 기준 바이너리가 아니다.

### 별도 첨부 빌드

- 경로: `F:\바탕화면\lakin\client.exe`
- 크기: 1,257,472바이트
- SHA256: `731b861b1a3d7f10652e8c92785c157cd9fae37aa3786bf3fbf3d3bc45ad202f`
- 같은 Delphi/VCL·640×480×16 계열이다.
- 기준 원본은 `prxyauth.dll` / `LookupUser`, 첨부는 `cjconnector.dll` / `ConnectorKey` 연동 문자열·호출 경로를 가진다.
- 로그인 payload 및 주요 응답 처리 구조는 동일 계열이다.
- 두 빌드의 리소스 56개 중 41개 내용 해시가 일치했다.
- 크기·날짜·일부 리소스 차이만으로 최신 빌드 순서를 확정할 수 없다. 첨부 빌드의 실제 서버 호환성도 미검증이다.

### king1_3fc.exe 설치본

- 설치파일: `C:\Users\rosto\Downloads\king1_3fc.exe`
- 추출 위치: `D:\게임제작\king1_3fc-전체추출`
- InstallShield 계열이며 게임 파일은 431개. Group1/5=루트, Group2=Map, Group3=Sprite, Group4=wav로 대응했다.
- 설치본 client.exe는 기준 원본과 크기는 같지만 내용은 다르다. 비교한 CODE/DATA는 같고 일부 폼 리소스가 달랐다. 설치본이 더 최신이라고 확정할 근거는 없다.
- 현재 원본 폴더는 설치본 파일이 일부 합쳐진 상태이므로 순수한 단일 배포본으로 취급하면 안 된다.

근거: `D:\게임제작\analysis\클라이언트-비교.md`, `client-comparison.json`, `client-resource-manifest.json`, `attached-client-evidence.json`.

## 3. 로그인 화면과 캐릭터 선택 조사

**확인**

- 외부 `D:\게임제작\마지막왕국\nlogon.jpg`에 USER NAME / PASSWORD / CONFORM 및 START / CONTINUE / DELETE / PASSWORD / QUIT가 그려져 있다.
- EXE의 TFRMLOGON에는 ILBNew, ILBContinue, ILBDelete, ILBChange, ILBQuit 컨트롤이 존재한다.
- BtnNewClick, BtnContinueClick, BtnDeleteClick, BtnPassWordClick, BtnQuitClick 이벤트가 연결돼 있다. 그림만 남아 있는 메뉴가 아니다.
- 로그인 송신 함수 0x467ae4는 모드 1/2/3에 따라 opcode 4/3/5를 선택한다. 삭제 모드는 확인 대화상자를 거친다.
- 로그인 응답 처리 0x468060은 응답 4에서 로그인 창을 닫는다.
- 대조한 서버 로그인 경로는 이름으로 Player를 직접 찾거나 생성한다. 복수 캐릭터 슬롯 목록을 먼저 보내고 선택받는 단계는 그 경로에서 확인되지 않았다.

**미확인**

사용자가 기억하는 “캐릭터 여러 명이 서 있고 하나를 클릭하는 별도 선택 화면”의 존재는 확인하지 못했다. 별도 폼이 없다는 사실만으로 커스텀 렌더링 화면까지 없다고 단정하지 않는다. 자동 로그인 수정이 그 선택창을 제거했다는 근거도 없다.

근거: `D:\게임제작\analysis\캐릭터선택-확인.md`, `character-selection-evidence.json`.

## 4. 접속·로그인·맵 로드 프로토콜

- 접속 주소는 외부 addr.adr에서 읽는다. 게임 포트 41380은 대조 서버와 일치한다. 파일은 설치본 병합/로컬 복구로 변경된 이력이 있으므로 예전 보고서의 IP를 현재값으로 가정하면 안 된다.
- 로그인 인코딩 전 payload: opcode 1바이트 + ID 32바이트 + 비밀번호 32바이트 = 총 65바이트.
- 로그인 opcode=3, 생성/삭제 관련 분기=4/5.
- 대조 서버는 ID와 비밀번호 버퍼 각각 처음 10바이트를 사용한다. 서버의 입력 제한과 클라이언트의 일부 검사가 일치하지 않는다.
- 접속 직후 명령2의 3바이트, 명령FF의 5바이트 전송 구조가 있다. 다른 빌드와 FF 내부값까지 동일하다는 뜻은 아니다.
- 자동 재접속 시 로그인 정보를 다시 보내는 경로가 있다.
- 통신 인코딩: 원시 3바이트를 6비트 값 4개로 나누고 각 값에 0x3B를 더하며, `2E 0A`로 끝낸다. 강한 암호화나 TLS로 볼 근거는 없다.

### 주요 주소

| 주소 | 내용 |
|---|---|
| 0x467ae4 | 로그인/생성/삭제 송신 |
| 0x468060 | 로그인 응답, case4에서 창 닫기 |
| 0x437394 / 0x43729c | 통신 인코딩/디코딩 관련 |
| 0x46b224 | 월드 패킷 dispatcher |
| 0x47298c | 맵 이름 처리 및 로드 경로 |
| 0x443410 / 0x443188 | 로컬 맵 읽기/parser |

### LoadWorld (opcode 0x1B)

offset은 opcode 포함, 인코딩 전 payload 기준이다.

| offset | 내용 |
|---|---|
| 0 | opcode 0x1B |
| 1 | time/dark 값 |
| 2 | 캐릭터 serial, 32비트 |
| 10 | 방향, 16비트 |
| 12 / 14 | X / Y, 16비트 |
| 16 | 외형 및 상태 영역 시작 |
| 38 | 월드 상태 바이트 |
| 39 | 맵 문자열 바이트 길이, 16비트 LE |
| 41 | 맵 문자열 |

- 맵 문자열은 `파일명,맵표시명` 형식이다. 클라이언트는 첫 쉼표 앞을 분리하고 `Map\`과 결합해 로컬 파일을 읽는다.
- 타일·오브젝트 세트 지정은 별도 opcode 0x35다. 맵 헤더의 HpTile.Til/HpObject.Obj를 실제 필수 파일명으로 단정하면 안 된다.
- 원본 parser는 맵 헤더 0x4C, 타일 셀4바이트, 오브젝트 레코드0x20을 읽는다. 외부 파일 구조와 대조됐다.
- 원본 클라이언트 폴더 106개 맵 조사 당시 105개가 ATZMAP1, vv0.map은 별도 ATZMAP2였다.
- 시작 마을과 연관된 32.map의 존재를 확인했다.

근거: `D:\게임제작\analysis\로그인-맵진입-분석.md`, `client-login-map-evidence.json`, `map-entry-disassembly.txt`, `transport-disassembly.txt`.
주의: 초기 분석 문서의 “실제 접속 미검증”은 작성 당시의 범위다. 이후 로컬 복구에서는 사용자가 마을·캐릭터 표시를 확인했다. 이는 원본 모든 맵/기능의 정상 동작을 검증한 것은 아니다.

## 5. EXE 내장 이미지·커서·사운드 추출

출력 폴더: `D:\게임제작\analysis\client-exe-media`

PE 리소스 56개를 REA로 열거했고, raw/에 전체 원시 payload를 보존했다. 델파이 폼 내부의 BMP/WAV도 별도로 탐색·추출했다. 추출 중 원본 EXE는 수정하지 않았으며 이후 SHA256이 기준값과 같은 것을 확인했다.

| 종류 | 추출 수 | 비고 |
|---|---:|---|
| BMP | 19 | 폼 내장9 + 표준 버튼 비트맵10 |
| ICO | 1 | 게임 아이콘 |
| CUR | 8 | 검 모양 등 마우스 커서 |
| WAV | 20 | 11025Hz, 8-bit, mono PCM |

- 이미지28개는 디코딩 확인. WAV20개는 헤더와 전체 PCM 프레임 읽기 확인. 청취로 용도를 모두 검증한 것은 아니다.
- WAV 길이는 약0.08~4.49초.
- JPG/PNG/GIF 및 Ogg/FLAC/ID3 MP3/MIDI 시그니처에서 추가 파일을 발견하지 못했다. 독자 압축이나 헤더 없는 데이터를 포함한 “모든 미디어의 부재”를 증명한 것은 아니다.
- `images/*.ico.png`, `*.cur.png`는 미리보기용 변환본이며 추출 수에 중복 집계하지 않는다.
- `index.html`: 이미지와 오디오 재생 목록.
- `contact-sheet.jpg`: 이미지 모음 미리보기.
- `manifest.json`: 파일별 위치, 크기, SHA256, 이미지 크기, WAV 길이.
- `rea-resources.json`: 전체 PE 리소스 Evidence.
- `forms.json`: Delphi 폼 트리, 컨트롤 이름·좌표·속성·이벤트.
- 재현 스크립트: `D:\게임제작\analysis\extract_client_media.py`, `inspect_reusable_data.py`.

## 6. 추출 이미지와 원래 사용 화면

| 폼/컨트롤 | 추출 파일 | 크기 | 용도 |
|---|---|---|---|
| TFRMATTRIB.Image1 | TFRMATTRIB_00086bbb.bmp | 136×360 | 능력치창 배경 |
| TFRMBOTTOM.Image1 | TFRMBOTTOM_00094013.bmp | 640×120 | 하단 UI 배경 |
| TFRMBOTTOM.Image2 | TFRMBOTTOM_000a8401.bmp | 121×103 | 추가 메뉴 그림 |
| TFRMCOUNT | TFRMCOUNT_000ac3d7.bmp | 139×86 | ID/금액 입력 형태 소형 창 그림 |
| TFRMEXCHANGE | TFRMEXCHANGE_000b5548.bmp | 140×143 | 거래창 |
| TFRMEXCHANGE | TFRMEXCHANGE_000c4073.bmp / 000c41ab.bmp | 각7×7 | 작은 UI 그림, 동일 내용 |
| TFRMITEM | TFRMITEM_0011ee01.bmp | 140×360 | 인벤토리·장비창 |
| TFRMITEM | TFRMITEM_0012bc87.bmp | 140×140 | 아이템 슬롯 창 |

파일은 모두 `D:\게임제작\analysis\client-exe-media\images` 안에 있다. 화면 용도는 폼 이름·컨트롤 및 그림 내용에 따른 해석이다. 모든 표시 조건을 실행으로 확인한 것은 아니다.

폼 리소스에는 이미지뿐 아니라 컨트롤 좌표·크기·초기 속성·이벤트 이름도 남아 있다. 예:

- 하단 BtnMagic → BtnMagicClick, BtnItem → BtnItemClick.
- 능력치 LbStrength/LbMagic/LbSpeed/LbVitality, 증가 버튼 LbCStrengthClick 등.
- FormKeyDown/FormKeyPress/FormKeyUp 및 채팅 EdChatKeyDown 등.

이벤트 이름의 존재는 실제 함수 구현의 전체 의미나 모든 단축키를 복원했다는 뜻이 아니다. 고정된 폼 Caption의 숫자나 기본값을 실제 게임 밸런스 수치로 재사용하면 안 된다.

## 7. 내장 사운드 ID와 용도 연결

TFRMHPMAIN.DXWaveList1.Items에 다음20개가 내장돼 있다. 모든 항목의 Looped=False. 서버 `D:\게임제작\위키제작\library\Misc.cs`의 EffectSound 상수20개와 ID가 일치한다.
아래 명칭은 **대조 서버 정의 기준**이다. 모든 원본 재생 경로를 관측했다는 뜻은 아니다.

| ID | 서버의 이름 | 추출 WAV |
|---|---|---|
| 1100 | FireBall | 000c6536.wav |
| 1101 | FireShot | 000c8008.wav |
| 1102 | FrameRound | 000ccbbc.wav |
| 1103 | FireHawk | 000d8d41.wav |
| 1104 | DragonOfFire | 000dff07.wav |
| 1105 | FrameRound2 | 000e952d.wav |
| 1200 | ElectronicBall | 000f32b2.wav |
| 1201 | ThunderCross | 000f8fd0.wav |
| 1300 | Pickup | 000ff2d2.wav |
| 1301 | Teleport | 0010043f.wav |
| 1302 | StoneCurse | 00104309.wav |
| 1303 | Heal | 00106efe.wav |
| 1400 | OpenBox | 00108f25.wav |
| 1401 | Congratulation | 001092e8.wav |
| 1402 | Armor | 001141c9.wav |
| 1403 | Weapons | 00115cdc.wav |
| 1404 | Accessory | 00118d7a.wav |
| 1405 | OK | 0011ae68.wav |
| 1406 | Attack | 0011c3fb.wav |
| 1407 | Shields | 0011cabc.wav |

WAV 위치: `D:\게임제작\analysis\client-exe-media\audio`.
외부 wav 폴더와 구분되는 EXE 내장 음원이다.

## 8. 마법·이펙트 관련 코드와 값

게임 규칙이 모두 EXE 안의 설정표 하나에 들어 있다는 증거는 없다. EXE 처리 코드, 외부 에셋/애니메이션, 서버가 전달하는 값으로 나뉜다.

### EXE에서 확인한 부분

- 0x4763cc: ID 변환 함수0x475894 호출 → `sprite\e%s.atz` 경로 구성 → 0x475b40에서 조회 → 조회 결과가-1이면 기본 인덱스로 분기한다.
- 0x475894: 변환된 문자열의 길이1/2/3에 따라 분기한다. 전체 입력 범위와 부호 해석은 추가 확인 대상이다.
- 0x470de4: 입력 레코드의 여러 바이트를 이펙트 조회 함수에 넘기고 반환값을 객체 필드에 저장한다. timeGetTime과 후속 상태 초기화를 호출한다.
- 객체 초기화의 모든 필드와 마법 패킷의 연결, 속도 단위, 궤적·명중 시점은 미확정이다.

### 서버 대조로 확인한 부분

`D:\게임제작\위키제작\script\spells\base\SpellSequence.cs`에 다음 필드가 있다.

`OnCastSprite, MovingSprite, OnImpactSprite, Thickness, Type, Speed, Streak`

`D:\게임제작\위키제작\model\Packets.cs`의 CurveMagic(opcode0x28)은 objectID, X/Y와 함께 위 설정을 바이트로 전송한다. Type의 소스 주석은0=발사, 1=프레임, 2=플라잉소드다. 이 명칭은 서버 작성자의 해석이며 원본 엔진 의미를 완전히 검증한 것은 아니다.

실제 예: `D:\게임제작\위키제작\script\spells\common\FireBall.cs`

- Name=FIRE BALL, 아이콘12, mType=Target2.
- DamBase=33, DamPl=8, ManaCost=32, ManaCostPl=0.
- 시퀀스=(40,23,15,0,0,16,0). 시전40/이동23/명중15, Type0, 속도 파라미터16.
- 대상 검색·TakeDamage를 실행하고 사운드1100과 CurveMagic을 전송한다.

위 값은 **보유한 복원 서버의 설정**이다. 당시 상용 원작 수치와 동일하다고 단정할 수 없다. DamBase와 ManaCost를 최종 피해량/최종 소모량으로 단정하지 말고 기본 Spell 및 계산 함수를 함께 봐야 한다. 속도16을16px/초로 해석할 근거도 아직 없다.

상세: `D:\게임제작\analysis\마법-클라이언트-설정-분석.md`.
완전한 Evidence: `D:\게임제작\analysis\magic-client-evidence.json`.

## 9. 키·마우스 조작 자료

외부 `D:\게임제작\마지막왕국\Help.txt`, `hotkey.att`에 아래 안내가 있다. 이는 **동봉된 도움말의 설명**이며 모든 키를 원본 실행 코드와 대조한 결과는 아니다. 두 파일은 설치본에서 추가/교체한 이력이 있어 기준 EXE와 버전이 완전히 일치한다는 보장은 없다.

| 조작 | 도움말에 적힌 의미 |
|---|---|
| I | 아이템창 |
| M | 마법창 |
| A | 능력치창 |
| N | 게시판 |
| V | 접속 사용자 정보 |
| Alt+X | 종료 |
| Shift+공격 | 제자리 공격 |
| Shift+드래그 | 아이템/마법 위치 이동 |
| 땅 클릭 | 이동 |
| 바닥 아이템 클릭 | 이동해서 줍기 |

입력 이벤트의 존재는 폼에서 확인했지만, 수정 가능한 범용 키 바인딩 표나 모든 키 할당을 추출한 상태는 아니다.
ClientIni.ini는 확인 범위에서 PATCH/서비스 연결 정보, gstmenu.ini는 별도 메뉴의 클릭 영역/외부 실행/음원 설정이다. 이를 게임 전체 환경 설정표로 취급하면 안 된다.

## 10. 관련 EXE의 역할

| 파일 | 확인한 내용 |
|---|---|
| lastking.exe | 패치 다운로드, CPatch.ini/patch.dat 처리, Client.exe 실행. 폼 제목v2.0을 client.exe 게임 버전과 혼동하지 말 것 |
| cwk.exe | Connection Wizard, 코드상V1.05. 모뎀/전화접속/직접 접속 설정 |
| gg.exe | 게그(게임머 클럽), Version0.99. 채팅/메일/사용자 검색/게시판/외부 실행 |

이 파일들에서 여러 캐릭터가 서 있고 클릭해서 입장하는 화면은 확인하지 못했다. 정적 분석 중심이며 모든 외부 연동 동작의 부재를 증명한 것은 아니다.

근거 폴더: `D:\게임제작\analysis`
관련 파일: `lastking-캐릭터선택-조사.md`, `cwk-gg-캐릭터선택-조사.md`, `lastking-evidence.json`, `cwk-evidence.json`, `gg-evidence.json`, `aux-forms.json`, `aux-resources.json`.

## 11. 원본 폴더 변경 이력 주의

사용자 요청으로 설치본의 차이 나는 파일을 합친 뒤, client.exe만 원래 백업으로 되돌렸다.

남아 있는 교체7개:
`addr.adr`, `CPatch.ini`, `ect.atz`, `Help.txt`, `item.atz`, `nmagic.jpg`, `patch.dat`.

추가13개:
`cw.ini`, `cwk.exe`, `cwlogo.bmp`, `FileData.dat`, `gg.exe`, `lastking.exe`, `patchaddr.txt`, `temp.atc`, `Map\qweak.map`, `Sprite\m214.atz`, `hotkey.att`, `qlog.att`, `sword.bmp`.

백업: `D:\게임제작\backups\설치본-덮어쓰기-20261017-180150`.
비교 상세: `D:\게임제작\analysis\추출본-용량비교.md`, `D:\게임제작\analysis\추출본-용량비교.json`, `D:\게임제작\analysis\추출본-용량차이.csv`.

- 예전 보고서의 qweak.map 누락은 추가 전 상태다. 현재도 누락됐다고 취급하지 말 것.
- item.atz는 교체 전후 프레임 수/형식이 달라 예전 ID표와 무조건 혼용하면 안 된다. Claude 문서상 교체 전214장RGB555, 교체 후184장 인덱스 형식이다. 이 내용은 Claude의 외부 형식 분석 결과로 참조한다.
- 같은 크기라도 내용이 다른 파일이 있다. 크기만으로 동일성을 판단하지 말 것.

## 12. 남은 미분석 항목

1. 모든 마법ID와 E*.atz, 애니메이션, 사운드의 완전한 대응.
2. 발사체 궤적, 속도 단위, 방향 처리, 연속/범위 효과의 원본 처리.
3. 시전 중 이동 제한, 명중 시점, 연속 사용에 대한 클라이언트 제어.
4. 캐릭터8자리 외형 코드의 전체 의미, 장비 합성, .atd와의 정확한 연결.
5. 원본의 그림자 팔레트 번호와 합성 방식.
6. 모든 키/마우스 이벤트 코드 대조, 설정 저장 위치.
7. 타이머/프레임 갱신/렌더링 순서의 전체 복원.
8. 커스텀 렌더링 방식의 별도 캐릭터 선택창 존재 여부.

문자열·클래스명·서버 주석만으로 미분석 내용을 원본의 확정된 사양으로 승격하지 말 것.

## 13. Evidence 및 보조 도구 색인

아래 파일은 모두 `D:\게임제작\analysis` 아래에 있다.

- `client-login-map-evidence.json`: 로그인/맵 REA Evidence.
- `character-selection-evidence.json`: 로그인UI/선택창 조사.
- `client-resource-manifest.json`: 비교 대상 리소스 위치·해시.
- `attached-client-evidence.json`, `client-comparison.json`: 다른 빌드 비교.
- `magic-client-evidence.json`: 효과 조회·ID 변환·객체 초기화의 완전한 Evidence.
- `client-exe-media\rea-resources.json`: 원본 리소스56개.
- `client-exe-media\forms.json`, `client-exe-media\manifest.json`: 폼 및 추출 목록.
- `inspect_client.py`: PE주소→파일 위치, Capstone 보완 분석.
- `read_aux_forms.py`, `inspect_reusable_data.py`: 델파이 폼 읽기.
- `extract_client_media.py`: 내장 미디어 추출·검증·HTML 목록 생성.

주요 REA Evidence ID:

- 리소스: `ev_12326ff606536db25ab6b88c904952dfad5976e5f6a20380bdd83cf6844b4e5c`
- 로그인 송신0x467ae4: `ev_19e8ddde071567f3af6ee823e838cd0d58b57e13a8e5e753d6b5e3415cdc1d3c`
- 로그인 응답0x468060: `ev_b8ea89825541158b911af5ea9a5255ee245f9c9ed4911eca78b519296f7e4c40`
- 월드dispatcher0x46b224: `ev_bf638b05e6a4408e84ea25a3c30c711687ea327863200b5152fd01c5c0d83a63`
- 맵로드0x47298c: `ev_1c48565dfca170730a97671c995903fc76d1e3d8ae29065f7a96c4fc58fbd902`
- 맵parser0x443188: `ev_a0f5e0d2daa60a51b02131cf2f89e38990cbbbb1b9d97ab0a7007e0b2b82b3cc`
- 효과 객체0x470de4: `ev_915d9d7478b5ea5ca7c0e3394c9312cdd9f5a76af9f6f1c7bd1803d344898f8a`
- ID변환0x475894: `ev_7ddbf4e2d558ebdebc7bde0197020d6a4193c2ddf587657aca541ad8504b2982`

기타 함수의 Evidence ID는 해당 JSON의 evidence_id 필드를 참조한다.