| [Nodes](#nodes) | [Collision](#collision) | [Lights](#lights) | [Build](#build) |
|---|---|---|---|
| Unity metres | X right | Y up | Z forward |

| <a id="nodes"></a>Nodes | Local pivot and placement | Triangles |
|---|---|---:|
| Board | Foot of the wall, +Z into the shop, 1.28 m wide, .19 to 2.21 m high, 10 cm thick | 2496 |
| Tunnel (`entrance_mesh.bin.gz`) | Same origin, down to 3.4 m behind the wall. Flattened by `Depth.cs` | 1569 |
| `entrance_paper.bin.gz` | Same origin. 79 frames at 30 per second, 47 x 47 points | 8464 with both sides |
| FloorSign | Foot centre, independent | 256 |
| Room / RoomShame / Corridor / Alcove0-9, PaperX, SignX, SignLampX, Exit, Lamps, ShameTube, ShameShut | Shared floor origin (0,0,0) | about 41000 |
| Rope | Middle of an alcove's opening, +Z to the corridor | 956 |
| Stud / StudGlow | On the floor | 112 / 48 |
| Pedestal / ShameFrame | CSV (x,0,z), yaw around Y | 620 / 640 |
| `room_cloth.bin.gz` | Same (x,topY,z) and yaw. 67 frames at 30 per second, front and back of each point | 7744 moving, 5240 at rest, 3184 on the floor |
| 29 nodes named by places.csv id | Base centre, same placement as the sheet | at most 1200 each |
| Shop / furnished rooms excluding awards and cloth | 21 pedestals, 8 niches | 1478 / 58555 |

| <a id="collision"></a>Collision and lights | Where |
|---|---|
| Walls, floor, furniture | `assets/layout.csv`, lines `solid` (centre, size) |
| Pedestal, local | (0,.54,.02), size (.74,1.08,.74) |
| Niche, local | (0,1.15,.02), size (1.14,2.3,.74) |
| <a id="lights"></a>Lamps | `assets/layout.csv`, lines `lamp`: hall, corridor, tube |
| Alcoves | `assets/layout.csv`, lines `alcove`: middle of the opening, yaw, width, depth |
| Eight spawn feet, face -Z | X = -.55 or .55, Z = 4.5, 3.5, 2.5, 1.5 |

| <a id="build"></a>Build from project root | Command with bpy, NumPy and Pillow environment active |
|---|---|
| Mesh, atlas, placements | `python -B tools/blender/bake.py` |
| Validate | `python -B tools/blender/verify.py` |
| Selected previews | `python -B tools/blender/render_gallery.py hall gallery absent shame new plan`, `render.py trophies sheet` |
