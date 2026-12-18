[UI 스프라이트 임포트 체크리스트]
1. Texture Type = Sprite (2D and UI) / Sprite Mode = Single(아틀라스면 Multiple 후 Sprite Editor Slice)
2. Pixels Per Unit: 프로젝트 UI 기준(보통 100) / Mesh Type = Full Rect / Generate Mip Maps 끔 / Filter: 핸드드로운이면 Bilinear, 픽셀이면 Point
3. Compression: None 또는 High Quality (UI 번짐 방지), Alpha Is Transparency 체크
4. 프레임(테두리) 이미지: Sprite Editor → Border(L/R/T/B) 지정 → Image.Type = Sliced
5. Fill 이미지(HP/MP): Image.Type = Filled, Fill Method = Horizontal, Fill Origin = Left, Fill Amount는 스크립트가 제어(수동 변경 X)
6. 영창 링: Fill Method = Radial 360, Origin = Top, Clockwise 체크
7. 잔상 바(HP): Fill 뒤(Hierarchy 위쪽)에 같은 스프라이트·옅은 색으로 배치, Raycast Target 끔
8. 장식/Fill 이미지 모두 Raycast Target 끔(성능), Canvas Scaler = Scale With Screen Size(1920x1080)
9. 아틀라스: Sprite Atlas 사용 시 Include in Build 체크, Tight Packing 끔(Filled 이미지 이슈 방지)
