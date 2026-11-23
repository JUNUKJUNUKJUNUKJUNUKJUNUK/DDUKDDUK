# 대사 음성 파일 이름 규칙

대사 한 줄(= `soeun_stories.json`의 `nodes` 항목 하나)마다 바뀌지 않는 **음성 키**를 붙이고,
같은 이름의 오디오 클립이 있으면 그 대사를 보여 줄 때 재생한다. 파일이 없으면 아무 소리 없이 넘어간다.

## 키 규칙

```
soeun_<노드 id>
```

- `<노드 id>`는 `soeun_stories.json`에서 그 대사의 `"id"` 값이다. 지금 대본의 노드 id는 이미
  activityId로 시작하므로(`d_karaoke_005`, `d_walk_rev1_012` 등) 따로 activityId를 다시 붙이지 않는다.
- 노드에 `id`가 비어 있으면 `soeun_<activityId>_<순번 3자리>`를 쓴다. 순번은 그 이야기 `nodes` 배열의
  0부터 세는 위치다. (현재 대본 822줄은 모두 id가 있고 서로 겹치지 않는다.)
- 영문 소문자·숫자·`_` 외의 문자는 `_`로 바꾼다. 대문자는 소문자로 바꾼다.
- 접두어 `soeun`은 `StoryData.VoicePrefix`. 지금 대본 파일은 임소은 전용이다.

예시

| 대사 | 노드 id | 음성 키 / 파일 |
| --- | --- | --- |
| 노래방 데이트, 소은 문자 「오빠, 오늘 장사 끝났어요?」 | `d_karaoke_002` | `soeun_d_karaoke_002` |
| 산책 데이트, 소은 “끝났어요..?” | `d_walk_rev1_005` | `soeun_d_walk_rev1_005` |
| 천문대(엔딩) 추가 대사 | `w_observatory_new_7` | `soeun_w_observatory_new_7` |

## 파일 위치와 형식

- 폴더: `Assets/PhonePrototype/Resources/Story/Voice/` (아직 없음. 첫 파일을 넣을 때 만든다)
- 파일: `<음성 키>.<확장자>` — 예: `Story/Voice/soeun_d_karaoke_002.ogg`
- Unity가 읽는 오디오 형식(wav/ogg/mp3)이면 확장자는 상관없다. `Resources.Load`는 확장자를 보지 않으므로
  **같은 키로 확장자만 다른 파일을 두 개 두지 않는다.**
- 녹음할 대사만 파일을 넣으면 된다. 주인공 대사·지문·문자처럼 음성이 없는 줄은 파일을 두지 않는다.

## 재생 동작 (코드)

- 키 계산: `StoryData.VoiceKey(int index)` (`Scripts/Data/StoryData.cs`)
- 재생: `StoryAudio.PlayVoice(key, enabled)` / `StopVoice()` (`Scripts/UI/StoryAudio.cs`)
- 호출 위치: `StoryApp.BuildScene` — 장면 대사창에 줄을 띄울 때.
  - 소리 끄기 상태이거나 스킵 중이면 재생하지 않는다.
  - 같은 대사로 화면만 다시 그려질 때(로그 열기, 폰 올리기 등)는 처음부터 다시 틀지 않는다.
  - 다음 대사로 넘어가면 이전 음성을 멈추고 새 음성을 튼다(새 음성이 없으면 멈추기만 한다).
  - 이야기를 끝까지 읽었거나, 이야기 화면을 벗어나거나, 소리를 끄면 멈춘다.
- 폰 문자 대화 화면(`BuildConversation`)에서는 음성을 틀지 않는다.
- 음량: 음성 전용 설정이 아직 없어서 마스터 음량만 따른다.

## 주의: 키가 바뀌는 경우

키는 노드 id에 묶여 있다. 다음 경우 이미 녹음한 파일과 대사가 어긋난다.

- 대본을 고치면서 기존 노드의 `id`를 바꾸거나, id를 순번으로 다시 매기는 경우
- `id`가 비어 있는 노드 앞에 줄을 끼워 넣어 순번이 밀리는 경우

그래서 녹음이 시작된 이야기는 **기존 노드 id를 유지한 채** 줄을 추가·수정해야 한다(새 줄에는 새 id).
`떡방앗간 > 대본 변환 (docx → JSON)` 도구(`Docs/SCRIPT_CONVERTER.md`)는 순번으로 id를 새로 매기므로,
그 출력을 녹음이 시작된 기존 이야기에 그대로 덮어쓰면 안 된다.
