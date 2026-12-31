# cwk.exe / gg.exe 조사

두 파일은 실행하지 않고 PE 리소스, Delphi 폼 및 이벤트 연결, 문자열과 일부 클릭 코드를 분석했다. 원본은 변경하지 않았다.

## cwk.exe

- 연결 마법사(Connection Wizard). 소개 코드 문자열은 V1.05, 소개 폼의 기본 라벨은 V1.0이다.
- 폼 6개: About, Auto, AutoEdit, Intro, Main, Setup.
- 주요 화면은 마지막왕국 전화접속, 모뎀 포트/속도, 직접 접속 및 텔넷 주소, 대기/전송 문자열 자동반응 설정이다.
- 코드 문자열에 cw.ini 및 lastking.exe가 있다. 캐릭터 선택 화면은 확인되지 않았다.

## gg.exe

- 제품 소개: 게그 (게임머 클럽), Version 0.99. 설명은 게이머를 위한 정보교환 및 메일 써비스.
- 폼 8개: About, Chat, Find, LogOn, Mail, Main, Notice, Setting.
- 주요 기능은 대화방, 우체국, 사용자 검색, 게시판, 게임 아이디/게임 내 모임 설정이다.
- 메인 폼의 직접 그리기 영역 PnScreenPaint(0x455044)는 캔버스에 이미지를 그린다. 클릭 PnScreenClick(0x455168)은 전역 문자열을 이어 명령행으로 구성한 뒤 외부 실행 API thunk를 호출한다. 캐릭터 슬롯별 위치 검사나 캐릭터 선택 패킷 전송은 이 클릭 처리에 없다.
- 캐릭터를 여러 개 세워 놓고 하나를 선택하여 게임에 들어가는 화면은 확인되지 않았다.

근거: aux-resources.json, aux-forms.json, cwk-evidence.json, gg-evidence.json. 일부 Delphi 메서드는 Ghidra 함수 정의가 없어 원본 바이트를 Capstone으로 확인했다. 정적 분석으로 모든 가능한 외부 연동 동작을 관찰한 것은 아니다.
