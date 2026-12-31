# 클라분석 — 원본 client.exe 정적 분석 도구

결과 문서: `D:\게임제작\인수인계_원본클라이언트해부.md`

EXE는 읽기만 한다. GPT 폴더(analysis 등)에는 쓰지 않는다.

## 준비
`libs\`에 capstone 5.0.9, pefile을 설치해 두었다 (`pip install --target libs capstone pefile`).

## 순서
```
python step1_classes.py > out\classes.txt   # 델파이 VMT 241개 → out\classes.json
python step2_funcs.py                       # 함수 경계·호출·문자열 → out\db.json
python step3_listing.py                     # 게임 코드 전체 주석 디스어셈블 out\game.asm, 색인 out\game_index.txt
python step4_sends.py                       # 클라→서버 송신 지점별 opcode
python step4b_sendlayout.py > out\send_layout.txt
```

## 개별 확인
- `python d.py 46b224` — 함수 하나를 이름·문자열·전역 변수 주석과 함께 출력.
- `python switches.py 46bfd8` — 함수 안의 점프 테이블을 case별로 풀기.
- `names.txt` — 손으로 붙인 이름(RTL, 전역 변수). `d.py`가 자동으로 읽는다.

## 메모
- 델파이 2 VMT 배치: self -64, method -40, dynamic -36, classname -32, instsize -28, parent -24.
- 점프 테이블은 코드 사이에 데이터로 들어 있어 선형 디스어셈블에서 깨져 보인다. `switches.py`로 푼다.
- `c'...'`처럼 깨진 문자열 주석은 대개 DATA 영역의 전역 변수 포인터다. `d.py`는 `&FrmHpMain`, `g_57c48c`처럼 표시한다.
