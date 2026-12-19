# Optional Manual CC0 Asset Downloads

Outbound network/TLS access was unavailable inside the automated build sandbox, so **Step 0 (`TheLastCall/Art/0 Generate Fallback Textures`)** generates seamless procedural 512×512 PBR texture sets (diffuse, OpenGL normal, roughness) into every folder below automatically.

To upgrade any surface or prop with real **CC0** scans (max 1K resolution), download from **Poly Haven** (`https://polyhaven.com`) or **ambientCG** (`https://ambientcg.com`), extract into the exact folder below, and re-run **TheLastCall/Art/1 Prepare Assets** + **2 Materials and UVs** + **4 Replace Props**.

## 1K PBR Texture Sets (`Assets/_Project/Art/Textures/<Folder>/`)

Name files `<folder>_diffuse.png`, `<folder>_normal.png` (OpenGL), and `<folder>_roughness.png`:

| Folder | Suggested CC0 Search Terms | Target Look |
| --- | --- | --- |
| `floor_wood/` | Poly Haven: `wood_floor_deck`, `worn_planks` / ambientCG: `WoodFloor051` | Dark worn wood floorboards |
| `dark_wood/` | Poly Haven: `dark_wood`, `wood_cabinet_worn_long` / ambientCG: `Wood066` | Doors, frames, banister, dark furniture |
| `wall_plaster/` | Poly Haven: `damaged_plaster`, `painted_plaster_wall` / ambientCG: `Plaster001` | Aged desaturated plaster wall |
| `wallpaper/` | ambientCG: `Wallpaper001` / faded striped wall | Faded old-house wallpaper |
| `kitchen_tile/` | Poly Haven: `checkered_pavement_tiles` / ambientCG: `Tiles074` | Worn matte kitchen tile with grout |
| `ceiling_plaster/` | Poly Haven: `plastered_wall_04` / ambientCG: `Plaster003` | Cool dark matte ceiling |
| `fabric/` | Poly Haven: `fabric_pattern_07` / ambientCG: `Fabric036` | Dark sofa & bed upholstery |
| `porch_stone/` | Poly Haven: `concrete_floor_worn_001` / ambientCG: `Concrete034` | Wet weathered porch slab |
| `ground/` | Poly Haven: `brown_mud_leaves_01`, `forest_ground_04` / ambientCG: `Ground037` | Dark wet exterior soil |

## CC0 3D Props (`Assets/_Project/Art/Models/<Name>/`, FBX preferred, ≤ 15k triangles each)

Place `.fbx` / `.obj` files (with textures beside them) inside matching folders. **Step 4** matches filenames containing these keywords automatically:

| Folder | Match Keywords | Suggested CC0 Source |
| --- | --- | --- |
| `sofa/` | `sofa`, `couch` | Poly Haven (`vintage_sofa`) / Kenney Furniture Kit |
| `armchair/` | `armchair` | Poly Haven (`ArmChair_01`) |
| `dining_table/` | `table`, `dining` | Poly Haven (`WoodenTable_01`) |
| `chair/` | `chair` | Poly Haven (`wooden_chair_01`) |
| `bed/` | `bed` | Kenney Furniture Kit (`bedSingle` / `bedDouble`) |
| `wardrobe/` | `wardrobe` | Kenney Furniture Kit / Poly Haven |
| `cabinet/` | `cabinet`, `drawer` | Poly Haven (`vintage_cabinet`) |
| `bedside_table/` | `bedside`, `nightstand` | Poly Haven (`wooden_nightstand`) |
| `lamp/` | `lamp` | Poly Haven (`vintage_desk_lamp`) |
| `frame/` | `frame`, `picture`, `mirror` | Poly Haven (`fancy_picture_frame_01`) |

> Note: Keep only **CC0** assets and record each downloaded pack in `CREDITS.md`.
