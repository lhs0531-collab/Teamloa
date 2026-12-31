# lastking.exe 조사

대상: `D:\게임제작\마지막왕국\lastking.exe`, 391,168바이트. SHA-256 `3f00b31babdeee4a1aa0f6430bce52db808a09c606ce385d78d508452299a00d`.

실행하지 않고 REA/Ghidra 정적 분석과 원본 바이트 디스어셈블을 사용했다. Ghidra가 일부 Delphi 이벤트 메서드와 import thunk를 함수로 정의하지 않아 해당 부분은 Capstone 디스어셈블로 보완했다.

확인한 주된 역할은 패치 다운로드 및 Client.exe 실행이다.

- PE 리소스에는 TFRMMAIN 한 개의 폼이 있다. 주요 컨트롤은 로고 이미지, ListBox, Close 버튼, ProgressBar1, StatusBar1, 소켓 두 개와 타이머다. 상태 표시 문자열은 Connecting ..., 0 byte, Actoz다.
- 폼 제목은 `The Last Kingdom v2.0`이다. 이것은 이 실행기의 제목이며 Client.exe의 게임 버전 1.3을 대체하는 근거는 아니다.
- CPatch.ini의 PATCH 설정, PATCH_ADDRESS/PATCH_PORT, patch.dat, @RequestPatchCount, @SetPatchCount 등의 패치 관련 항목이 있다.
- 0x44aea4의 연결 완료 처리는 ClientString TheLastKingdom1 및 Patch 문자열을 전송한다.
- 0x44ac20부터의 메서드는 Client.exe 명령행을 구성하고 파일 존재를 확인한 다음 0x44ad34에서 실행 API thunk를 호출한다.

이 파일에서 캐릭터를 여러 개 표시하고 클릭해 입장하는 선택창은 확인되지 않았다. 확인한 UI와 통신·실행 흐름은 패치 실행기에 해당한다. 정적 분석 결과이며 실제 실행 화면 전체를 관찰한 결과는 아니다.

REA 증거: `lastking-evidence.json`.
