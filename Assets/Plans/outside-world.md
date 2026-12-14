# Outside World & Waiting Room

## Goal
- Through the two side windows: an **urban street** with trees, sidewalks and parked cars, with city buildings behind.
- Through the door: a small **waiting room** (chairs, coffee table, plant, clock, painting).
- Both are **decoration only**: no interaction, no colliders, no extra lights, no shadow casting.

## Scene hierarchy
```
Room                      (existing psychiatrist room)
└── Limits                RoomBounds (keeps grabbables inside)
    └── Doorway Blocker   invisible BoxCollider behind the door
Outside
├── Ground                Sidewalk / Road / FarSidewalk, Left and Right
├── Trees                 Tree_Left_1..5, Tree_Right_1..5
└── Cars                  Car_Left, Car_Right
WaitingRoom
├── Shell                 Floor, Ceiling, Wall_Left, Wall_Right, Wall_Back
├── Furniture             Chair_Back_1..3, Chair_Side_1..2, CoffeeTable
└── Decor                 Plant_Table, WallClock, Painting
XR Origin (XR Rig)        + HeadBlocker
```

## Layout
Room interior is x ±2.5 m, z ±3.0 m. Windows are in the left and right walls, the door in the front wall (x 0.85 to 1.75).
```
 far sidewalk | road  | sidewalk |   ROOM   | sidewalk | road  | far sidewalk
 x -20.6..-16.6 | -16.6..-6.6 | -6.6..-2.6 |          | 2.6..6.6 | 6.6..16.6 | 16.6..20.6
                                  [door]
                         waiting room x -0.9..2.5, z -3.1..-7.1
```
- The street runs along Z on both sides, 80 m long. Sidewalks are 15 cm higher than the road (curb).
- Trees: 3 on the near sidewalk and 2 on the far sidewalk, per side. One parked car per side.
- **Buildings come from the HDRI skybox** (`urban_street_01`, a London street at eye height). Its horizon and parked cars line up with the real road, so no building models are needed.

## Performance rules
- Everything outside the room is **Batching Static**, with **Cast Shadows Off** and **no colliders**.
- No new lights. The waiting room is lit by the room's existing fill light and the ambient light.
- 1k textures. Ground and waiting room shell are plain cubes with tiled textures.
- Totals: outside ≈ 221k triangles (trees ≈ 195k), waiting room ≈ 39k.

## Assets
| Object | Used for | Source | License |
|---|---|---|---|
| `urban_street_01` (2k HDRI) | Skybox: sky, buildings, distant city | https://polyhaven.com/a/urban_street_01 | CC0 |
| Linden Tree (GLB converted to OBJ) | Street trees | https://mint.gg/free-3d-models/linden-tree | CC0 |
| `covered_car` | Parked cars | https://polyhaven.com/a/covered_car | CC0 |
| `asphalt_02` | Road | https://polyhaven.com/a/asphalt_02 | CC0 |
| `concrete_pavement` | Sidewalks | https://polyhaven.com/a/concrete_pavement | CC0 |
| `GreenChair_01` | Waiting room chairs | https://polyhaven.com/a/GreenChair_01 | CC0 |
| `modern_coffee_table_01` | Waiting room table | https://polyhaven.com/a/modern_coffee_table_01 | CC0 |
| `floor_tiles_06` | Waiting room floor | https://polyhaven.com/a/floor_tiles_06 | CC0 |
| `potted_plant_04` | Plant on the table (already in project) | https://polyhaven.com/a/potted_plant_04 | CC0 |
| `wall_clock` | Waiting room clock (already in project) | https://polyhaven.com/a/wall_clock | CC0 |
| `fancy_picture_frame_01` | Waiting room painting (already in project) | https://polyhaven.com/a/fancy_picture_frame_01 | CC0 |
| `Wall_Beige`, `Ceiling_White` materials | Waiting room walls and ceiling (reused) | already in project | CC0 |

Rejected:
- Poly Haven trees: 0.3 to 17M triangles. `jacaranda_tree` alone is a 132 MB FBX, over GitHub's file limit.
- `modular_urban_apartments_facade`: a modular kit (147 loose pieces, 270k triangles). A full facade per side would be about 250k triangles. The HDRI shows buildings for free.
- `street_lamp_02`: a small wall-mounted lamp, not a street post.

## VR limits
- **Walls and furniture** already have colliders. Smooth movement goes through the XR Origin's CharacterController, so it is blocked by them.
- **`HeadBlocker`** (on the XR Origin): physically walking or leaning (or the XR simulator) moves the head without the CharacterController. When the head gets within 15 cm of a solid object, the rig is pushed back sideways. Grabbables, the door and seats are ignored.
- **`Doorway Blocker`**: an invisible collider in the wall opening, just behind the closed door panel. It doesn't get in the way of the door handle, and it stops both the player and thrown objects when the door is open.
- **`RoomBounds`**: if a grabbable ends up outside the room while not held (pushed through a wall or window while held, then let go), it is put back at its last position inside the room.
