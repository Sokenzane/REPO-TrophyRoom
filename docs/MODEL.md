| [Nodes](#nodes) | [Collision](#collision) | [Lights](#lights) | [Build](#build) |
|---|---|---|---|
| Unity metres | X right | Y up | Z forward |

| <a id="nodes"></a>Nodes | Local pivot and placement | Triangles |
|---|---|---:|
| Board | Foot of the wall, +Z into the shop, 1.28 m wide, .19 to 2.21 m high, 10 cm thick | 2496 |
| Tunnel (`entrance_mesh.bin.gz`) | Same origin, down to 3.4 m behind the wall. Flattened by `Depth.cs` | 1569 |
| `entrance_paper.bin.gz` | Same origin. 79 frames at 30 per second, 47 x 47 points | 8464 with both sides |
| FloorSign | Foot centre, independent | 256 |
| Room / Exit / Lamps / ShameTube | Shared floor origin (0,0,0) | 11426 / 316 / 444 / 96 |
| Pedestal / ShameFrame | CSV (x,0,z), yaw around Y | 620 / 640 |
| `room_cloth.bin.gz` | Same (x,topY,z) and yaw. 67 frames at 30 per second, front and back of each point | 7744 moving, 5240 at rest, 3184 on the floor |
| 26 nodes named by places.csv id | Base centre, same placement as the sheet | at most 1200 each |
| Shop / furnished hall excluding awards and cloth | 19 pedestals, 7 niches | 2752 / 28542 |

| <a id="collision"></a>Suggested boxes | Centre XYZ | Size XYZ |
|---|---|---|
| Floor / ceiling | (0,-.05 or 3.85,0) | (13,.1,10) |
| Side walls | (±6.55,1.9,0) | (.1,3.8,10) |
| End walls | (0,1.9,±5.05) | (13,3.8,.1) |
| Pedestal, local | (0,.54,.014) | (.73,1.08,.758) |
| Niche, local | (0,1.14,.035) | (1.138,2.28,.738) |
| Pillars | (2.322,1.77,±4.68) | (.5,3.54,.5) |
| Rope and posts | (-5.49,.52,.29) | (.38,1.04,1.68) |
| Cartons | (-5.58,.54,4.38) | (1.6,1.08,.92) |
| Plant | (-6.023,.75,3.45) | (.914,1.5,.88) |
| Exit panel | (-1.05,1.18,4.82) | (1.42,2.36,.34) |
| Exit trigger | (-1.05,1.1,4.35) | (1.4,2.2,.6) |
| Eight spawn feet, face -Z | X = -1.53 or -.57, Y = .02 | Z = 3.68, 2.66, 1.64, .62 |

| <a id="lights"></a>Lights | XYZ | Suggested Unity range (m) |
|---|---|---:|
| Main pendants | (-1.05,2.93,3.15 / .27 / -2.61) | 4 |
| Guest pendants | (4.43,2.93,2.7 / 0 / -2.7) | 3.8 |
| Cold tubes | (-4.52 or .18,2.45,-4.11) | 2.8 |
| Portrait / exit | (-2.13,2.97,-3.22) / (-1.05,2.45,4.46) | 2 / 2.6 |
| Won display spots | (x,2.4,z), 45° down | 1.8 |
| Preview fill | (-3.81 or 1.83,2.91,0) | 4 |

| <a id="build"></a>Build from project root | Command with bpy, NumPy and Pillow environment active |
|---|---|
| Mesh, atlas, placements | `python -B tools/blender/bake.py` |
| Validate | `python -B tools/blender/verify.py` |
| Selected previews | `python -B tools/blender/render.py room-half walk shame` |
