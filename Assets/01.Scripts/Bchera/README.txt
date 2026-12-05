Bchera UI 사용법

씬
- Assets/00.Scenes/Bchera/00.Scene/title.unity: 타이틀
- Assets/00.Scenes/Bchera/00.Scene/setting.unity: 설정 패널 단독 확인 (ESC로 열기/닫기)
- Assets/00.Scenes/Bchera/00.Scene/ending.unity: 크레딧 → 감사 문구 → 암전 → 기존 타이틀 → 페이드 인
화면은 런타임 생성이 아니라 씬에 저장된 Canvas UI다. Hierarchy에서 직접 배치한다.

설정 패널 재사용
Assets/03.Prefabs/Bchera/SettingsPanel.prefab을 다른 씬의 Canvas 아래에 배치한다.
씬에 EventSystem과 UI Input Module이 있어야 한다. Open(), Close(), Toggle()을 버튼 이벤트 등에서 호출할 수 있다.
패널 루트는 켜두어야 ESC를 받을 수 있다. 표시 여부는 자식 Panel이 담당한다.
기본적으로 게임 시간을 정지시키지 않는다. opened / closed 이벤트로 해당 씬의 입력 중단과 복귀를 연결한다.
기존 DLJ의 SettingUI와 SettingAction은 별개 전투 시스템이므로 이 작업에서 수정하지 않는다.
파괴 여부는 SetDestroyed(bool)로 전달한다. 파괴 상태에서도 열 수 있고, 음량 조작 허용 여부는 Allow Volume When Destroyed로 변경한다.
현재 파괴 외형은 색상과 간단한 선으로 표시한다. Normal Background / Destroyed Background의 Image 및 자식들을 원하는 아트로 교체한다.

사운드
기존 공용 AudioMixer의 Master, SFX, BGM 노출 파라미터에 연결되어 있다.
게임 AudioSource는 이 믹서의 해당 그룹으로 출력해야 한다. 기존 SoundManager는 이미 이 그룹을 사용한다.
음량 기본값은 100%. Remember Volume을 켜면 Bchera.Audio.* PlayerPrefs에 저장한다.
끄면 프리팹 슬라이더의 값을 초기값으로 사용한다. 게임 진행 저장 데이터와는 별개다.
다른 믹서는 Mixer와 파라미터 이름 3개를 바꾸면 된다.

외형 교체
- 폰트: SettingsPanel, TitleUI, EndingUI의 Font에 TMP Font Asset을 지정한다.
  기존 Galmuri11 SDF를 기본으로 사용한다. 다른 TTF는 TMP Font Asset으로 만든 후 넣는다.
  슬롯이 비어 있으면 각 텍스트의 기존 폰트를 유지한다. Inspector 변경 또는 컴포넌트 메뉴의 '공통 폰트 적용'으로 반영한다.
  타이틀 폰트는 Menu에만 적용하며 설정 패널은 자체 Font를 사용한다.
- 문구: Game Title, 각 버튼의 Label, Credits, Thank You의 TextMeshPro 텍스트에서 직접 수정한다.
- 버튼: 각 Button의 Image / Source Image와 Color, Transition에서 교체한다. 필요하면 Image Type을 Sliced로 바꾼다.
- 배경: Canvas/Background 또는 설정 Window 하위 Image를 교체한다. 이미지 원색을 쓰려면 Image의 Color를 흰색으로 설정한다.
- 배치: RectTransform, CanvasScaler에서 변경한다. 기본 기준 해상도는 1920x1080이다.

타이틀 동작 연결
New Game Scene은 현재 Assets/00.Scenes/DLJ/PlayerTest.unity로 임시 연결되어 있다.
실제 시작 씬으로 바꾸거나, 빈 값으로 두고 New Game Requested 이벤트에 기존 게임 초기화 함수를 연결한다.
이 스크립트는 기존 저장 데이터를 삭제하지 않는다.
저장 시스템이 없으므로 이어하기는 기본 비활성이다. 저장 데이터 확인 후 SetContinueAvailable(bool)을 호출하고
Continue Requested 이벤트에 기존 로드 함수를 연결한다. 여기서 임의의 저장 형식이나 가짜 저장 데이터를 만들지 않는다.
나가기는 빌드에서 Application.Quit, 에디터에서는 Play 모드 종료를 수행한다.
웹에서는 브라우저 탭을 강제로 닫지 않는다.
Build Profiles의 기존 씬 순서를 보존하고 Bchera 3개 씬과 PlayerTest를 추가했다.
게임을 타이틀부터 시작하는 빌드를 만들 때에는 title을 Scene List의 맨 앞으로 이동한다.

엔딩
Ending Flow의 EndingUI에서 Scroll Speed, Speed Multiplier, Thank You Seconds, Fade Seconds를 조정한다.
Space를 누르는 동안 가속하며, 즉시 스킵하지 않는다. 시간 정지 상태에서도 진행한다.
Play On Start를 끄면 외부 엔딩 완료 이벤트를 BeginEnding()에 연결해 시작할 수 있다. 중복 시작은 무시한다.
씬을 이동하면서도 암전을 유지하고, 기존 타이틀의 페이드 인이 끝나야 타이틀 입력을 허용한다.
엔딩 스크립트는 씬 루트 Ending Flow에 두고, Fade Overlay도 별도 루트 Canvas로 유지한다.

에디터 도구 / 검증
Bchera > Rebuild UI Scenes and Settings Prefab은 초기 배치를 다시 만드는 도구다.
직접 수정한 3개 씬과 프리팹을 덮어쓰므로, 일반적인 외형 수정에는 실행할 필요가 없다.
Tests/Bchera/Run-Tests.ps1은 작업용 복사본에서 생성과 PlayMode 검증을 수행한다.
