# 리벳 아트 제작 기록

2026-12-03. 사용자가 쿠폰용 신규 캐릭터 1명을 요청해 자력 회수원 리벳을 제작했다. 내장 `image_gen` 도구를 사용했으며 CLI/API 키는 사용하지 않았다.

- 최종 게임 애셋: `Assets/Resources/Art/GuardianMotion-Rivet-v1.png`
- 1774×887 PNG, 실제 알파 채널. 6열×3행, 이동 4프레임·사격·피격과 기본/금색/얼음색 도색.
- 원본: `/Users/user/.codex/generated_images/01a1687a-f25a-7161-9e74-67b7d9e398ae/exec-ae242e83-0505-406f-a303-76b358e1bfcb.png`
- 스타일·배치 참고: 기존 `Assets/Resources/Art/GuardianMotion-Luke-v1.png`. 기존 캐릭터 파일은 교체하지 않았다.
- CharacterArt의 초상/정지 포즈와 GuardianMotion의 이동/사격/피격에 연결했다. 대원 목록·쿠폰·홈·전투·동작 체험에서 같은 애셋을 사용한다.

## 최종 생성 프롬프트

```text
Use case: stylized-concept. Create a NEW game-ready transparent PNG character sprite atlas for the mobile game Scrap Guard, matching only the polished charming 3D chibi robot rendering style and exact atlas organization of the attached reference. The reference is a style and layout guide, NOT the character to copy. New original playable character: Rivet, a magnetic scrap salvager robot, distinctive rounded square navy faceplate with expressive bright mint eyes, compact ivory and burnt-orange industrial armor, chunky navy boots, a visible horseshoe electromagnet backpack, large horseshoe magnet tool in one hand and small magnetic rivet gun in the other. Cute heroic silhouette, clean broad forms, friendly expression, premium collectible appearance readable at tiny game size. EXACT atlas grid: SIX equal columns and THREE equal rows, landscape 2:1 canvas, no borders or lettering. Each of the 18 cells contains exactly one complete full-body robot, same scale, standing baseline, facing front-left three quarter view. Keep 12% transparent margin within each cell, absolutely no overlap between cells, all tools and feet inside each cell. Columns 1-4 are four distinct frames of a walk cycle (alternating feet, lift and contact), column 5 is firing the magnetic rivet gun, column 6 is a small hurt recoil. Row1 base ivory/burnt-orange/navy armor with mint energy; row2 same design and poses but gold armor and amber energy; row3 same design and poses but cool silver/ice blue armor and blue energy. Preserve identity proportions and exact tool design across all 18 cells. Lighting soft studio top-left, textured but clean painted metal. Transparent background with real alpha, NO floor, NO backdrop, NO cast ground shadow, NO checkerboard baked in, NO floating debris or companion characters, NO text, NO logo, NO watermark. This is an original new sprite sheet with a very different silhouette from the reference.
```
