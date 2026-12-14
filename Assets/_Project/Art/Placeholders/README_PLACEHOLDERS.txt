THE DEADLINE RUSH — Pixel Art (Agent D / M13)
====================================================
PPU = 16 for ALL sprites below. Filter Mode = Point, Compression = None, Mip Maps OFF.

Tiles (16x16) .......... Art/Placeholders/Tiles/
  tile_floor_dorm / hallway / library / lab / canteen / secret
  tile_wall.png
  tile_carpet.png

Characters (16x24) ..... Art/Placeholders/Characters/
  player_idle_{down,left,right,up}.png
  npc_idle_down.png
  player_walk_sheet.png  — 64x48, grid 16x24, 4 columns (D,L,R,U) x 2 rows (idle, step)
  npc_walk_sheet.png     — same layout
  Art/Animations/ chứa 8 clip đi bộ lặp, mỗi nhân vật có 4 hướng.

UI ..................... Art/Placeholders/UI/
  icon_interact_e.png    — 16x16, gán vào Interactable prompt "E"
  frame_panel_9slice.png — 48x48, border 8px (Slice)
  frame_button.png       — 48x16
  frame_header.png       — 64x12

Props .................. Art/Placeholders/Props/
  prop_bed, prop_computer, prop_phone, prop_door, prop_bookshelf,
  prop_counter, prop_loop_record

Thay pixel art final: giữ NGUYÊN tên file + PPU để Prefab/Scene không gãy (M13b).
