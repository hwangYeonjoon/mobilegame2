# 0.43.0 실행·패키지 검증

2026-12-03 최종 확인. Unity 6000.3.7f1, Apple M1, macOS 창 540×960. 테스트 전용 로컬 프로필을 사용했다. Google 계정, 운영 진행, 실제 결제/광고 보상을 사용하지 않았다.

- [EditMode](editmode.json): 188/188 통과. 이후 바뀐 로봇 텍스처의 축소 필터링과 홈 이미지 크기는, 최종 Mac/Android 빌드와 Mac 화면으로 확인했다.
- [화면 검사](report.txt): 한국어·영어 10화면, 360×800 긴 화면 1개, 자연 전투 2화면, 오류 0. 아래 보존 이미지는 QA 화면으로 마케팅/스토어에 올리지 않는다.
- [첫 조립](first-assembly.txt): seed 17 자동 조작의 특화형 첫 조립·탑승 17.73341초. 첫 90초 실행이며 사람 플레이 시간·평균 난이도를 뜻하지 않는다.
- [전투 재생](replay-verification.json): Unity 입력을 .NET 시뮬레이션으로 재생해 처치 347, 탑승 2, 체력 1180이 일치했다. [압축 입력](runtime-replay-salvage.json.gz)은 원본과 바이트 단위로 동일하다.
- [Android 패키지 검사](apk-verification.json): 47 / 0.43.0, ARM64, API 26~36, v2 서명·16KB ZIP/ELF 정렬·백업 비활성·FileProvider 검사 통과. APK 크기는 개발 빌드 크기이며 Play 다운로드 크기가 아니다. Android 실행·물리 기기 성능은 미검증이다.
- 영문 카탈로그 2,492개, 누락/형식 검사 오류 0.

## 화면

[한국어 홈](ko-01-home.png) · [영어 홈](en-01-home.png) · [긴 화면 홈](ko-08-tall-home.png) · [조립](ko-02-assembler.png) · [세부 선택](ko-03-options.png) · [드롭 종류 전시용 QA 장면](ko-04-pickups.png) · [영어 결과](en-05-result.png) · [자동 조작 중 실제 첫 로봇](natural-07-first-robot.png)

드롭 종류 장면은 다섯 종류의 가독성을 비교하기 위해 만든 테스트 fixture다. 첫 조립 시간과 재생 검증은 별도의 새 전투에서 실제 드롭·이동·수집·조립 입력만으로 측정했다.

## 재현

- Unity EditMode 전체 실행; `Tools/check_localization.py`.
- macOS `ProjectBuilder.BuildMac` 이후 실행 파일에 `-smoke -salvageSmoke -profilePath <새 테스트 프로필> -smokeOutput <출력 폴더>`.
- `dotnet build Tools/CoreChecks/CoreChecks.csproj` 이후 `python3 Tools/verify_runtime_replays.py <출력 폴더>`.
- Android `ProjectBuilder.BuildAndroidSalvageQA` 이후 `Tools/verify_apk.py --qa` (`SCRAP_ANDROID_PLAYER`로 현재 Unity AndroidPlayer 경로 지정).

생성 이미지 방식·저장 위치·최종 프롬프트는 [art-prompts.md](art-prompts.md)에 있다. 배포 차단 사유와 다음 절차는 [릴리스 문서](../../34-salvage-and-assembly-043.md)를 따른다.
