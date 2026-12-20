# Poly Haven scans

Downloaded 2026-12-19 from the Poly Haven API (`https://api.polyhaven.com/files/<id>`) at 1k.
License: CC0 1.0, no credit required (https://polyhaven.com/license).
Each file's SHA-256 is the `oid` in its Git LFS pointer.

| Asset | Kind | Page |
|---|---|---|
| brown_mud_leaves_01 | texture: Diffuse, nor_gl, Rough, AO (JPG) | https://polyhaven.com/a/brown_mud_leaves_01 |
| brown_mud_rocks_01 | texture: Diffuse, nor_gl, Rough, AO (JPG) | https://polyhaven.com/a/brown_mud_rocks_01 |
| cobblestone_floor_08 | texture: Diffuse, nor_gl, Rough, AO (JPG) | https://polyhaven.com/a/cobblestone_floor_08 |
| castle_brick_broken_06 | texture: Diffuse, nor_gl, Rough, AO (JPG) | https://polyhaven.com/a/castle_brick_broken_06 |
| root_cluster_01 | model: FBX, diff JPG, nor_gl and rough EXR | https://polyhaven.com/a/root_cluster_01 |
| root_cluster_02 | model: FBX, diff JPG, nor_gl and rough EXR | https://polyhaven.com/a/root_cluster_02 |
| single_root | model: FBX, diff JPG, nor_gl and rough EXR | https://polyhaven.com/a/single_root |
| dead_tree_trunk | model: FBX, diff JPG, nor_gl and rough EXR | https://polyhaven.com/a/dead_tree_trunk |
| dead_tree_trunk_02 | model: FBX, diff JPG, nor_gl and rough EXR | https://polyhaven.com/a/dead_tree_trunk_02 |
| tree_stump_01 | model: FBX, diff JPG, nor_gl and rough EXR | https://polyhaven.com/a/tree_stump_01 |
| boulder_01 | model: FBX, diff JPG, nor_gl and rough EXR | https://polyhaven.com/a/boulder_01 |

The slice uses brown_mud_leaves_01 and every model except root_cluster_02. It imports them from
`game/Assets/Slice/Art/PolyHaven` through `PolyHavenSetup.cs`, which inverts each roughness map
into the smoothness alpha URP Lit reads.
