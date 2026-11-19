# TempleOS FlapBat 이식 분석 및 차이 기록

## 1. 원본 출처 및 확보 자료

- **원본 게임**: Terry A. Davis, TempleOS `Demo/Games/FlapBat.HC`
- **텍스트 교차 검증**:
  - `https://templeos.info/Wb/Demo/Games/FlapBat.HC.HTML`
  - `https://raw.githubusercontent.com/cia-foundation/TempleOS/archive/Demo/Games/FlapBat.HC`
- **무손실 DolDoc 바이너리 스프라이트 확보**:
  - `https://raw.githubusercontent.com/tinkeros/TinkerOS/main/Demo/Games/FlapBat.HC` (7,842 bytes; `BI=1..4` 각 355 bytes, `BI=5` 594 bytes 전부 무손실 추출)
  - 참고: `cia-foundation/TempleOS` 미러는 Git 줄바꿈 변환으로 바이너리 청크 내 `0x0D 0x0A` 바이트가 일부 손실되어 있었으므로, 무손실 원본인 TinkerOS 아카이브에서 스프라이트 청크를 추출하고 텍스트 코드는 양쪽이 동일함을 확인함.
- **참조한 TempleOS 커널/그래픽/사운드 원본 파일**:
  - `Kernel/Display.HC` (`WinDerivedValsUpdate`: 창 픽셀 크기 계산)
  - `Kernel/FontStd.HC` (`sys_font_std[256]`: 공식 8×8 비트맵 폰트)
  - `Kernel/KMisc.HC` (`Ona2Freq`, `Snd`: PC 스피커 주파수 계산)
  - `Kernel/KMathB.HC` (`Clamp`, `RandU16`, `Rand`)
  - `Adam/Gr/GrPalette.HC` (`gr_palette_std[16]`: 공식 16색 팔레트)
  - `Adam/Gr/Gr.HH`, `Adam/Gr/GrSpritePlot.HC` (`CSprite`, `Sprite3`, `SpriteInterpolate`)
  - `Adam/Gr/GrInitB.HC` (`pen_brushes[thick]`: 굵기별 펜 브러시)
  - `Adam/Gr/GrMath.HC` (`Line`, `Circle` 고정소수점 래스터라이저)
  - `Adam/Snd/ASnd.HC`, `Adam/Snd/SndMusic.HC` (`Saw`, `Note2Ona`, `Play`, `tempo=2.5`, `stacatto_factor=0.9`)

## 2. 원본 코드에서 확인한 핵심 사양 (100% 소스 기반)

| 항목 | 원본 근거 | 이식 구현 |
|---|---|---|
| 창 해상도 | `WinHorz(1, TEXT_COLS/2)` (40 cols × 8 = 320), `WinVert(2, TEXT_ROWS/2)` (29 rows × 8 = 232) | `320×232` 고정 픽셀 버퍼 (`FilterMode.Point`) |
| 배경/팔레트 | `Fs->text_attr = LTGRAY<<4 + WHITE`, `gr_palette_std[16]` | 16색 팔레트 정확 일치, 배경 `LTGRAY (#AAAAAA)` |
| 스프라이트 | `BI=1..4` 벡터 박쥐 4프레임(29명령어) + `BI=5` 17×24 달 비트맵 | 원본 바이트 배열 무손실 내장 후 `TempleSprite.Plot` / `Interpolate` 실행 |
| FloodFill 안전장치 | `limit_flood_fill_dc = DCNew(32,40)` → `(16,32)` 플롯 → `(0,0)!=TRANSPARENT` 시 투명 채우기 → `GrBlot(bat_x-16, bat_y-32)` | 동일 크기 `32×40` 버퍼로 동일 절차 실행 |
| 물리 틱 | `AnimateTask`: `Sleep(1)` (`JIFFY_FREQ = 1000Hz`) | `1ms` 고정 타임스텝 누적 실행 |
| 날갯짓·활강 | `delta_phase = -0.005 * Min(1, (tS-flap_time)/0.5)`, `delta_phase < 0 ? bat_y += 75*delta_phase; delta_phase += 0.000015 : bat_y += 0.15`, `flap_up -> delta_phase = 0.005` | 원본 수식·상수 그대로 이식 |
| 반딧불이 | `BUGS_NUM = 32`, `BORDER = 6`, `GLOW_PERIOD = 3.0`, `frame_x -= 0.1/ms`, `Saw(ts+phase, 3.0) < 0.2 ? (i&1 ? YELLOW : LTGREEN) : BLACK`, 3픽셀 `(x,y), (x+1,y), (x,y-1)` | 원본 그대로 이식 |
| 충돌 판정 | `Abs(x - bat_x) < 10 && Abs(y - bat_y) < 10` (`BAT_BOX = 10`) | 원본 그대로 이식 |
| 사운드/원곡 | Terry A. Davis 원곡 `Play("4eB5E4B5C4B5EsEFqE4eB5E4B5C4B5EsEF5qE4eA5D4ABA5DsDCqD4eB5E4B5C4B5EsEDqE")`, 채집 시 `Snd(74)` + `0.125s` BGM 일시정지 | 실시간 PC 스피커 사각파 합성기 + MML 시퀀서로 구현 |
| 시작 팝업/HUD | `PopUpOk("Use <SPACE> to flap.\nHold down to glide.")`, 좌상단 `Bugs:%3.1f%% Time:%3.2f Best:%3.2f`, 완료 시 중앙 빨간 `Game Completed` | `FontStd.HC` 8×8 비트맵 폰트로 동일 배치 |

## 3. 원본 대비 확인된 차이 및 근거

1. **실행 환경(OS 창틀 vs 스마트폰 내장 뷰포트)**:
   - TempleOS 원본에서는 데스크톱 전체(`640×480`) 좌상단 사분면에 OS 메뉴바(`File/Play`)와 파란색 윈도우 테두리가 함께 표시됩니다.
   - Unity 스마트폰 이식판에서는 게임 영역 자체(`320×232`)를 비율 왜곡 없이 표시하고, OS 메뉴바의 `Restart`/`Exit` 기능과 모바일 터치 `FLAP/GLIDE` 홀드 조작부를 게임 화면 바깥 여백에 배치했습니다.
2. **난수 생성기(`RandU16` / `Rand`)**:
   - TempleOS 커널은 TSC 기반 64비트 LCG(`LIN_CONGRUE_A/C`)를 사용하며, Unity C#에서는 `TempleRandom`으로 원본 64비트 수식과 하위 16비트/62비트 추출을 사용합니다. 명시적 비제로 시드로 재현할 수 있습니다. 기본 실행은 시작 시각을 시드로 쓰며 매 호출의 GetTSC XOR까지 같지는 않습니다. 단순히 범위가 같다는 이유로 원본과 분포가 같다고 판단하지 않습니다.
3. **최고 기록 저장(`RegWrite` vs `PlayerPrefs`)**:
   - TempleOS 레지스트리 `TempleOS/FlapBat` 대신 Unity `PlayerPrefs("TempleOS/FlapBat/best_score")`에 저장합니다(초기값 `9999.0` 동일).
4. **오디오 출력 방식(하드웨어 PIT 8254 vs Unity `OnAudioFilterRead`)**:
   - x86 PC 스피커 포트(`0x42/0x61`) 직접 제어 대신 Unity 오디오 스레드에서 동일 주파수(`Ona2Freq`)의 사각파를 실시간 합성합니다. 스마트폰 설정의 `소리 켜기/끄기` 및 마스터/음량 설정을 따릅니다.
5. **원본 TempleOS VM 실기 비교 여부**:
   - 공식 TempleOS ISO를 QEMU에서 실제 부팅해 안내창·박쥐·달·벌레와 SPACE 날갯짓/포획을 확인했습니다. 원본 실제 플레이에서 37.5% 포획 화면을 확보했습니다. FlapBat 전체 입력 트레이스 및 보간 픽셀의 일치, 원곡 파형의 비교는 수행하지 않았습니다. BlackDiamond의 별도 픽셀 일치 검증을 FlapBat의 검증으로 대체하지 않습니다.

## 4. 이번 수정의 원본 근거

- 공식 ISO `Distribution/FlapBat.HC`의 다섯 청크는 TinkerOS 미러와 바이트 단위로 일치한다.
- Init은 PopUpOk가 닫힌 뒤 한 번만 실행한다. 준비 화면에서 난수를 추가 소비하지 않는다.
- tS는 시스템 가동 시간이다. 테스트용 clockStart를 제공하며 기본 실행은 Unity 가동 시간을 시작점으로 쓴다. 첫 Space가 잘못 약한 날갯짓이 되지 않는다.
- 0.25초 렌더 프레임과 25회 0.01초 프레임의 물리·포획 상태가 같음을 검사한다. 0.1초 이상 시간을 버리던 코드를 제거했다.
- CheckBugs의 eat_timeout에 따른 SongTask 재개를 완료 상태에서도 원본 그대로 보존한다.
- 안내창은 TempleOS의 OS 창 관리자를 이식한 것이 아니라 게임 컨테이너 안의 같은 문구로 표시한다. 원본 OS 팝업의 화면 위치·메뉴·창 프레임을 동일하게 재현했다는 뜻은 아니다.
