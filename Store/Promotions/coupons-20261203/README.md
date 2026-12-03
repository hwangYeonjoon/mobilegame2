# 리벳 쿠폰 영상 게시 기록 — 2026-12-03

Google Play 0.44.0(48) 공개와 운영 서버 쿠폰 활성화를 확인한 뒤 게시했다.

| 플랫폼 | 계정 | 공개 영상 | 쿠폰 |
| --- | --- | --- | --- |
| YouTube Shorts | 이선생 게임공방 / @mrGrooveSpher | https://youtube.com/shorts/vh_G_baXNOs | `SGYT` |
| TikTok | 비스타 / @mr7rp6 | https://www.tiktok.com/@mr7rp6/video/7714935455866785044 | `SGTT` |

공통 보상은 **리벳 영구 해금 + 골드 500 + 공용 부품 5**. 0.44.0 이상에서 서버 계정 연결 후 **설정 → 쿠폰 등록**으로 받는다. 두 코드는 `social-welcome-v1`의 채널별 코드이며, **서버 계정당 캠페인 1회**이므로 중복 수령할 수 없다. 채널별 쿠폰 수령과 UTM을 구분하며, 공유된 쿠폰만으로 원래 시청 채널을 완벽하게 판별할 수는 없다.

- 720×1280, 19초, H.264/AAC. 각 영상과 설명에 해당 채널 쿠폰·보상·조건을 표시했다.
- 0~5초: 0.44 리벳 개발 정지 화면. 5~11초: 기존 0.41 Android 에뮬레이터 로봇 탑승 플레이. 11~19초: 0.44 쿠폰 수령 개발 정지 화면. 화면과 게시글에 출처 구간을 명시했다.
- 음악: Overdrive — Alexander Ehlers (tricksntraps), CC0 1.0. 기존 프로젝트의 라이선스 기록을 사용했다.
- YouTube 공개 완료 안내, 제목·설명·저작권 검사 문제 없음 확인. 한국어, 게임 카테고리, 아동용 아님, 기존 플레이 영상 연결.
- TikTok 13:49 KST 게시, Studio에서 공개 범위 `모두` 및 게시 목록 확인. 공개 URL에서 19초 재생·전체 쿠폰 설명·프로모션 콘텐츠 표시 확인. 자체 브랜드 홍보로 표시했다. 음악 저작권 검사 문제 없음. 선택적 콘텐츠 검사 라이트가 진행 중일 때 플랫폼의 게시 계속 기능을 사용했으며, 검사 완료를 주장하지 않는다.
- 유료 광고 집행은 하지 않았다. TikTok Lite에서 별도 재생 확인은 하지 않았다.

각 JSON에 게시 URL·영상 해시·설명 원문을 보관했다. 생성 도구는 `Tools/prepare_coupon_shorts.py`와 `Tools/render_coupon_caption.swift`; 게시된 캠페인 덮어쓰기를 차단한다. 원본 개발 캡처는 로컬 `TestResults/coupons-rivet-runtime/screens`에 있다.

## YouTube 쿠폰 안내 보완 — 2026-12-03

설명을 펼쳐야 코드를 볼 수 있고 제목과 댓글에는 코드가 없다는 사용성 문제를 보완했다. 제목을 `[쿠폰 SGYT] 리벳 무료 해금 + 골드 500 | 고철 수호대 #Shorts`로 변경하고, 설명 첫 줄에 코드, 이어서 등록 경로·보상·설치/계정 연결 순서를 배치했다. 공개 쇼츠에서 제목과 설명 반영을 확인했다.

`youtube-pinned-comment.txt`의 안내 댓글을 게시하고 `@mrGrooveSpher님이 고정함` 표시를 확인했다. 댓글 URL은 https://www.youtube.com/watch?v=vh_G_baXNOs&lc=UgyUMC8iJvGujbVrA054AaABAg 이다. 기존 영상 파일과 공개 URL은 유지했다.
