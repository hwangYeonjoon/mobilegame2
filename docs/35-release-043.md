# 0.43.0 프로덕션 제출 기록

## 2026-12-03 09:52 KST 확인

**0.43.0 (47) - Robot assembly & salvage**를 Play Console 프로덕션에 업로드하고 기존 대상 7개국 **100% 출시**로 저장한 뒤, `검토를 위해 변경사항 전송`을 실행했다.

게시 개요에서 `검토를 위해 변경사항 1개를 전송했습니다` 메시지와 `검토 중인 변경사항`의 해당 출시 항목을 확인했다. Google 빠른 검사는 진행 중이며 화면에는 최대 14분으로 표시됐다. 검사가 성공하면 심사로 전달된다. 이는 승인이나 이용자에게 업데이트 제공 완료를 뜻하지 않는다. 관리형 게시가 사용 중지되어 있어 승인 후 자동 게시된다.

- [게시 개요](https://play.google.com/console/u/0/developers/8898884610263017382/app/4972707747613434942/publishing)
- [프로덕션 출시 검토](https://play.google.com/console/u/0/developers/8898884610263017382/app/4972707747613434942/tracks/4697550166870366653/releases/5/review)
- 트랙 `4697550166870366653`, 출시 `5`.
- 이 제출에는 프로덕션 버전 1개만 포함한다. 스토어 정보·상품·가격·국가 설정 변경은 없다.

## 제출 번들

- 소스 커밋: `41be6d09d23a8577f9a5fadafa0574914441c531`.
- 파일: `Builds/Android/ScrapGuard-0.43.0-47.aab`.
- 크기: **115,256,048 bytes**.
- SHA-256: `6122ccbf821818d6ce3de9a7f7439111b3fee7db25ada23fb4959e9b6bd73981`.
- 기존 고철수호대 업로드 인증서 일치, JAR 서명·bundletool 검증 통과.
- 패키지 `io.github.hwangyeonjoon.scrapguard`, code 47 / 0.43.0, API 26~36, ARM64, debuggable=false, 네이티브 라이브러리 6개 모두 ELF 16KB 정렬 확인.
- [검증 결과](reports/release043/bundle-verification.json).

## Play 확인

- 업로드된 App Bundle 행에서 47 / 0.43.0 / API 26 이상 / target 36 / arm64-v8a 확인.
- 지원 기기 감소 **0대**. 휴대전화 8,577대, 태블릿 4,865대 등 기존 지원 범위 유지.
- 예상 신규 설치 **114MB**, 이전 대비 **+9.02MB**. 이것은 Play 화면의 설치 크기이며 AAB 파일 크기와 구분한다.
- 출시 차단 오류 없음. 가독화 파일과 네이티브 디버그 기호 미업로드 경고 2개는 남아 있다.
- 출시 노트 한국어(ko-KR), 영어(en-US) **2/2개 언어** 인식·미리보기 확인.

## 운영 확인과 남은 확인

API·DB 정상, 유지보수 해제, commerce=production, newSales=true, ads=production, RTDN=true. 환불 복구 pending=0, needsAttention=false를 확인했다. 실제 광고 노출·실결제를 새로 수행했다는 뜻은 아니다.

운영 `/v1/release`: latestBuild=46 / latestVersion=0.42.0, minimumBuild=43, combatRules=30, playAvailable=true. 아직 심사 중인 47을 공개 최신 버전으로 안내하지 않았다. 서버 코드·규칙·DB는 변경하지 않았다.

공개 승인 이후 Play 설치/업데이트와 저장 유지, Android 물리 기기의 터치·성능을 확인하고 운영 최신 버전 안내를 47 / 0.43.0으로 바꾼다. 기존 Mac 자동 검증과 Android 패키지 검증은 [기능 검증 기록](reports/salvage043/README.md)을 참조한다.
