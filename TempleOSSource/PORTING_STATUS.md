# TempleOS 원본 이식 작업 상태

작업 브랜치 `work/templeos-faithful-ports`. 최초 작업 시 저장소가 없어 현재 프로젝트를 Git으로 초기화하고 수정 전 스냅샷을 커밋했다.

## 출처

- Terry A. Davis, TempleOS 5.030 공식 배포판 `https://templeos.org/Downloads/TempleOS.ISO`.
- 게시자 MD5 `2facf5d7cfa08de4c47aede4a64cfb44` 일치.
- 배포판은 RedSea 파일시스템이다. 7-Zip으로 일반 ISO 추출이 되지 않아 `Kernel/KernelA.HH CDirEntry`, `Kernel/Compress.HC ArcEntryGet/ArcExpandBuf`에 따라 `extract-distribution.mjs`로 복원했다.
- `Distribution/*.HC`는 바이너리 스프라이트를 포함하는 배포판 원본이다. `*.source.txt`는 첫 NUL 앞 텍스트를 Latin-1로 옮긴 열람용 파일이다. TempleOS 특수 기호는 해당 문자셋으로 해석해야 한다.
- `manifest.json`은 TinkerOS 미러에서 확보한 원본의 해시, `Distribution/distribution-manifest.json`은 공식 ISO 추출 해시다.
- `sprite-audit.json`에서 다섯 게임의 모든 스프라이트가 공식 ISO와 TinkerOS 미러 사이에 바이트 단위로 일치한다.
- 웹 검토 자료는 https://templeos.info/Wb/Demo/Games/BlackDiamond.HC.HTML 및 같은 경로의 FlapBat/BomberGolf/Varoom/CastleFrankenstein이다.

## 공통 구조

기존 `GameCatalog`, `GamesApp`, `GameLauncher`, `GameSession`, `GameInputAdapter`, `TempleCanvas`, `TempleSprite`, `TempleAudioAdapter`를 재사용한다. 새 게임은 `ITempleGame`으로 분리한다. 홈 → GamesApp → GameLauncher → GameSession.Close → GamesApp의 기존 흐름을 사용한다.

게임 프레임버퍼는 16색 인덱스와 Point 텍스처다. BlackDiamond는 원본 WinBorder(OFF)/WinMax 창 계산에 따라 640×472이며 가로 컨테이너에서 물리 픽셀 정수 배율로 표시한다. 운영체제 메뉴바 역할의 재시작/종료와 터치 버튼은 프레임버퍼 밖에 있다. FlapBat는 기존 세로 컨테이너와 320×232 버퍼를 사용한다.

## BlackDiamond 함수 대응

| HolyC 원본 | Unity C# | 내용 |
|---|---|---|
| Init | BlackDiamondGame.Init | 128개 오브젝트, RandU32%3000/%640, j 비트별 타입, Y만 정렬해 연관 관계 분리, 체어리프트 1개 |
| Compare/QSortI64 | Array.Sort(savedY) | 다른 배열을 같이 정렬하지 않음 |
| bd_restart | Restart | 저장된 좌표를 복원, x=320,y=0, 페널티 초기화 |
| BlackDiamond/ScanKey | Step, QueueDirection, GameInputAdapter | 방향 입력마다 10픽셀, 가로 경계 래핑, SPACE 동일 코스, ENTER 새 코스, ESC 종료 |
| Sleep(10) 루프 | Tick | 10ms마다 y+=2, scrn_top_y++ |
| 스크롤 내부 Sleep(1) | Tick/scrollTicks | 화면 아래를 넘으면 1ms마다 화면 상단을 2픽셀 이동해 중앙까지 따라감 |
| SPACE 복귀 애니메이션 | Tick/returning | 1ms마다 y/top -4, x를 중앙으로 1픽셀 접근 |
| DrawIt 첫 루프/ROP_COLLISION | DrawFrame, BlackDiamondBitmap.Collisions | y-32..y 구간의 원본 장애물 스프라이트를 먼저 그리고 스키어의 불투명 픽셀과 흰색 이외의 픽셀을 비교 |
| DrawMan | DrawMan | 충돌 상태의 BI=2, 정상 BI=1 |
| DrawRunningWolf | DrawObject/PlotRotated | BI=6/7, 48×38 클리핑, 반전, 0.4*sin(7*t), 보이는 늑대를 호출마다 3픽셀 추적 |
| Sprite3 SPT_BITMAP | BlackDiamondBitmap.Plot | ISO에서 추출한 9개 원본 청크의 오프셋·stride·투명 인덱스 사용 |
| Sprite3ZB/GrBlot3/Mat4x4MulXYZ | PlotRotated | 32.32 행렬·산술 시프트·DDA·중복 픽셀 생략·미러로 원본 비트맵 샘플링 |
| DrawUpperChairLift | DrawUpperChairLift | BI=8/9, 595/121/800/13 상수와 cosh 처짐, 굵기 2 |
| Snd(58)/Beep | TempleAudioAdapter.Snd / Tick | 충돌음, 완료 시 62번 음 500ms + 쉼 200ms, 최고점이면 두 번 |
| RegExe/RegWrite | ReadBest/Shutdown | 독립 PlayerPrefs 키, 기본 최고점 9999 |
| RandU32/RandU16 + Seed | TempleRandom | 64비트 overflow와 HolyC 연산 우선순위 적용 |

### BlackDiamond 입력

| 원본 | 키보드 | 터치 |
|---|---|---|
| SC_CURSOR_* | 방향키 | 화면 밖 방향 버튼 |
| CH_SPACE | Space | 재시작 |
| newline | Enter | 새 코스 |
| CH_ESC/CH_SHIFT_ESC | Escape | 종료 |

### 확인된 환경 차이와 검증 범위

- 원본 DrawIt은 OS 화면 갱신에 종속되고 주석에도 30fps 전후로 불규칙하다고 기록되어 있다. 이식판은 33ms에 한 번 DrawFrame을 실행한다. 따라서 같은 입력과 seed만으로 페널티·늑대 위치가 모든 TempleOS 장비와 일치한다고 보장할 수 없다. 해당 두 동작은 렌더 횟수별 추가 비교가 필요하다.
- 키보드 반복은 TempleOS가 받는 장치 반복 이벤트를 Unity의 500ms 대기/33ms 반복으로 명시했다. 원본 개별 이벤트의 10픽셀 이동은 동일하지만 OS 반복 설정에 따른 차이가 있다.
- 원본 기본 난수는 GetTSC를 매 호출 XOR한다. 이식판은 시작 시각으로 seed를 잡고 이후 원본 비타이머 난수 수식을 사용한다. 명시적 seed=1 검증 경로를 제공한다.
- 회전에서 발견한 음수 좌표 정수화와 중복 픽셀 처리 차이를 수정했다. 원본 Mat4x4MulXYZ의 32.32 산술 시프트와 GrBlot3의 중복 픽셀 생략을 적용했다. 공식 ISO의 Sprite3ZB와 +0.2라디안 / -0.3라디안 미러 두 사례를 각각 1,824픽셀 대조해 차이 0을 확인했다. 모든 각도에 대한 증명은 아니다.
- BlackDiamondChecks는 128개 범위/정렬, 독립 BigInt 검산 PRNG 시퀀스, 1초 진행량, 방향키 이동, 실제 스프라이트 충돌/투명도, 복귀, 새 코스, 완주/최고점/종료를 확인한다.
- 공식 ISO를 QEMU에서 실제 부팅해 BlackDiamond 활강·방향 입력·재시작을 확인했다. Seed(1), x=330,y=200,screenTop=100인 원본 DrawIt의 DC 버퍼와 C# DrawFrame 302,080픽셀의 차이가 0이었다. 이 장면에는 화면에 보이는 늑대가 없다. 전체 입력 트레이스와 프레임별 점수 일치는 검증하지 않았다. 자세한 절차는 EXECUTION_VERIFICATION.md에 있다.

## 기존 FlapBat

기존 구현과 검사를 재사용하고 원본과 다른 난수·초기화·시계·시간 누락을 수정했다. 원본 5개 바이너리 스프라이트가 ISO와 일치함을 확인했다. 원본 DrawIt/CheckBugs/Init/SongTask/AnimateTask 및 FlapBat → FlapBatGame의 대응은 기존 `Assets/PhonePrototype/Scripts/Games/Docs/FLAPBAT_PORT_NOTES.md`에 있다. 기존 검사에서 날갯짓·활강·32마리 포획·완료·재시작·게임 목록 복귀가 통과했다. System.Random을 TempleRandom으로 교체했고, 팝업 닫기 전 숨은 Init이 난수를 추가 소비하지 않도록 했다. 첫 날갯짓에는 원본 시스템 가동 시간을 사용하며 렌더가 느려도 1ms 틱을 버리지 않는다. 원본 CheckBugs에 있는 완료 후 사운드 태스크 재개 조건도 보존했다. QEMU 원본에서도 날갯짓과 벌레 37.5% 포획을 직접 확인했다. 전체 입력 트레이스·보간 프레임 픽셀·원곡 파형의 일치 검증은 남아 있다.

## 다음 단계 원본 분석

BlackDiamond의 실제 조작과 원본 비교를 마친 다음 순서대로 진행한다.

### BomberGolf

- DrawIt은 월드 배경과 오브젝트를 카메라 중심으로 변환하고 비행기 스프라이트는 화면 중앙에 고정한다. Yellow/Brown 디더 배경, 원본 10개 스프라이트, 파괴된 타깃의 Blink 애니메이션과 연기 계산이 필요하다.
- Init은 600×600 지도, 나무 64개, 타깃 10개를 생성하며 처음 3개는 벙커, 나머지는 탱크다.
- AnimateTask는 dt를 측정하고 Sleep(10)한다. theta는 dt*(thetaf-theta)로 목표각에 접근한다. x/y는 dt*v*sin/cos로 진행한다.
- 탱크는 속도 10, 인덱스 홀짝에 따라 ±dt*pi/16로 선회한다.
- BombDrop은 -x-0.8*3*v*sin(theta), -y-0.8*3*v*cos(theta) 위치를 저장한다. 화면에서 임의의 탄도 곡선을 추가하면 안 된다.
- 낙하 3초, 폭발 0.25초 뒤 BombHit. 원본 SqrI64 변환을 거친 거리 제곱이 400 미만일 때 타깃 파괴다.
- Up/Down은 속도 10 단위, 범위 20..300. Left/Right는 목표각을 1/(abs(Wrap(thetaf-theta,-pi))+2*pi)만큼 조절한다. 선회와 폭탄만 KeyStrokes에 더한다. 최소 키 입력 기록을 저장한다.
- BombDrop의 Sweep은 입력 태스크를 3초 점유하고 AnimateTask는 계속 실행한다. Unity에서 이를 단순 비동기 즉시 연속 투하로 바꾸면 원작 동작이 달라진다.
- 미구현. 목록에 추가하지 않았다.

### Varoom

- InitTrack → TrackSlice → CoupleEnds로 반경 10000, 폭 2000, 숄더 200의 원본 직선/곡선 순서를 생성한다. 1도 슬라이스와 DipY의 다섯 굴곡을 보존해야 한다.
- TrackFind는 현재 트랙에서 앞뒤로 최근접 점을 찾는다. InitBushes는 512개 수풀을 트랙맵의 빈 영역에만 배치한다. Init은 차량 8개를 코스에 분산한다.
- AnimateTask는 10ms마다 I32 좌표에 이동량을 더한다. 다른 차량 속도 2500, 다음 트랙에 따른 방향을 사용한다. 플레이어 코스 이탈은 track_map 픽셀이 Yellow인지로 판정하고 속도를 1% 감속한다.
- 차량 충돌은 원본 정수 거리 제곱과 CAR_LENGTH/2 기준이다. distance가 총 길이를 넘고 시작 쪽 트랙 절반으로 돌아와야 완주한다.
- MPUpdateWin/PrepPoly는 원본 투영·클리핑·깊이 버퍼로 도로를 그리고, VRTransform은 플레이어 차량을 투영한다. Unity 표준 카메라 레이싱으로 대체할 수 없다.
- Up 속도 +300, Down -900(0 하한), Left/Right dtheta를 ±pi/60 조정하며 이 값이 유지된다. Enter 재시작, Esc 종료다.
- 미구현. 목록에 추가하지 않았다.

### CastleFrankenstein

배포판의 원본과 6개 스프라이트를 확보했다. 앞 네 게임의 품질 검증 후 착수한다. 현재 미구현이다.
