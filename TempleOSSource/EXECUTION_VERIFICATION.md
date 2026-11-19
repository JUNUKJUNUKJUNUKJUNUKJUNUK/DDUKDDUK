# 실행 검증과 남은 작업

## 현재 범위

전체 컬렉션은 아직 완료되지 않았다. 현재 설치되는 모듈은 새 BlackDiamond와 기존 코드를 보완한 FlapBat 두 개다. BomberGolf·Varoom은 원본 확보 및 1차 분석까지만 진행했으며 실행 목록에 넣지 않았다. CastleFrankenstein도 미구현이다. 다음 작업은 PORTING_STATUS.md의 순서와 아래 인계 사항을 따른다.

## 원본 실행

공식 TempleOS 5.030 ISO를 QEMU TCG에서 실제 부팅했다. VM에는 호스트 디스크를 연결하지 않았고 네트워크를 끈 상태로 ISO와 RAM만 사용했다. BlackDiamond의 활강·방향 입력·SPACE 재시작, FlapBat의 안내창·SPACE 날갯짓과 벌레 포획을 확인했다. 원본 FlapBat의 37.5% 포획 화면을 저장했다. 최고 기록까지 원본을 완주한 비교는 아니다.

- original-blackdiamond3.png: 원본 실제 활강 화면.
- original-blackdiamond-controls.png: 원본 방향/재시작 입력 뒤 화면.
- original-flapbat-start.png: 원본 실제 게임 시작.
- original-flapbat-flap.png: 원본 SPACE 입력 뒤 37.5% 포획.

## 동일 상태 픽셀 비교

원본 OS의 다른 창과 커서는 게임 프레임을 가릴 수 있다. 따라서 원본 DrawIt과 Sprite3ZB를 실제 TempleOS의 DCNew 버퍼에 그린 뒤 QEMU QMP pmemsave로 body 바이트를 읽었다. 원본 함수를 흉내 낸 별도 렌더러로 만든 기준 이미지가 아니다. 절차는 VerifyBlackDiamond.HC에 있다.

| 검사 | 원본과 C# 상태 | 비교 픽셀 | 다른 픽셀 |
|---|---|---:|---:|
| BlackDiamond DrawIt | Seed(1), x330, y200, top100, penalty0, best9999 | 302080 | 0 |
| 늑대 BI6 Sprite3ZB | 48×38, (24,32), +0.2 rad | 1824 | 0 |
| 늑대 BI6 미러 | x24 축, -0.3 rad | 1824 | 0 |

전체 DrawIt 장면의 늑대는 화면 밖에 있다. 늑대는 별도 두 회전 사례로 비교했다. 이는 해당 상태의 렌더 일치이며 모든 각도나 전체 플레이의 일치를 증명하지 않는다. 보고용 늑대 PNG에서는 투명 인덱스만 흰 배경으로 표시했고, 수치 비교에는 원본 255 투명 바이트를 그대로 사용했다. blackdiamond-original-vs-unity.png는 왼쪽이 원본, 오른쪽이 Unity다.

## Unity 검증

Unity 6000.3.28f1의 실제 그래픽 디바이스를 사용하는 batchmode에서 TemplePortChecks.Run을 실행했다. BlackDiamond의 128개 생성 범위·정렬·난수·10px 이동·픽셀 충돌·재시작·새 코스·완주·기록·종료 검사가 통과했다. FlapBat의 누름/뗌·활강·연타 약화·32마리 포획·완료·재시작·목록 복귀와 원본 난수/초기화·느린 렌더 프레임 검사가 통과했다.

1080×1920, 1920×1080, 1440×900 세 크기에서 실제 uGUI를 카메라 타깃으로 렌더해 캡처했다. 이 세 해상도 이미지는 오프스크린 Unity 렌더이며 각각 별도 Game View를 수동 조작한 캡처라고 주장하지 않는다. 터치 컴포넌트의 누름/뗌, 상단 재시작/종료의 onClick, Point 필터, 종횡비, 목록 복귀도 검사했다. 앞선 Windows 플레이어에서도 게임 앱에서 BlackDiamond를 실행해 원본 그래픽 표시를 관찰했다. 최신 코드의 전체 키보드 플레이를 자동 검사한 것은 아니다.

Windows 64bit 빌드는 verified-build.log에 Build Finished, Result: Success를 기록했다. 기존 연애 시뮬레이션의 데이터·캐릭터·스토리·호감도·Liquid Glass 소재·LINE Seed KR 설정은 변경하지 않았다. 게임 목록의 TempleOS/이식 안내 문구는 제거했고 출처는 개발 문서에 유지했다.

## 알려진 차이와 미검증

- BlackDiamond 원본 DrawIt은 OS의 가변 갱신 횟수에 의존해 페널티와 늑대 이동을 변경한다. Unity는 33ms 주기를 사용한다. 전체 시드/입력 트레이스로 점수와 늑대 궤적까지 같다는 검증은 아직 없다.
- BlackDiamond 키 반복은 500ms 지연/33ms 반복 어댑터다. 개별 이벤트의 10px 이동은 같지만 TempleOS 장치 반복 설정과 차이가 날 수 있다.
- 기본 난수는 시작 시각으로 시드를 잡는다. 원본의 매 호출 GetTSC XOR를 동일하게 재현할 수는 없다. 비제로 고정 시드에서는 원본 수식을 사용한다.
- FlapBat 전체 보간 프레임의 픽셀 비교, 두 게임의 오디오 파형/태스크 재개 타이밍 비교, 실제 모바일 터치 기기 검증은 남아 있다.
- TempleOS 창 관리자를 복제하지 않았다. 게임 밖의 실행/종료/가상 버튼은 기존 스마트폰 컨테이너를 사용한다.
- GPU/CPU 정식 프로파일링과 장시간 리소스 누수 시험은 하지 않았다.

## 이어서 작업

1. BlackDiamond의 렌더 횟수를 기록한 고정 입력 재생으로 후반 늑대 추적·충돌 점수를 원본과 대조한다. 회전 도형 두 사례 일치를 전체 게임 완료로 확대하지 않는다.
2. FlapBat의 고정 clockStart/Seed와 원본 시간·입력 로그를 대응시키고 보간/원곡을 대조한다.
3. 그 뒤 BomberGolf를 구현한다. 원본 Sweep 3초의 입력 태스크 점유, 3.25초 후 SqrI64 폭발 판정, 행렬/디더/연기 및 사운드를 보존한다. 임의 탄도나 Rigidbody를 추가하지 않는다.
4. Varoom의 원본 도로/수풀/차량 mesh 스트림과 소프트웨어 투영·정수 이동을 복원한다. 원본 3D 기능을 Unity 기본 레이싱으로 대체하지 않는다.
5. 네 게임의 품질 검증 전에는 CastleFrankenstein을 목록에 넣지 않는다.

재검사: Unity.exe -batchmode -projectPath <프로젝트> -executeMethod TteokBangatgan.Phone.EditorTools.TemplePortChecks.Run -quit -logFile <로그>. TEMPLE_PORT_OUTPUT와 TTEOK_FLAPBAT_DIAG 환경 변수로 이미지 출력 경로를 지정한다. 이 문서는 미완료 상태를 이어가기 위한 체크포인트다.
