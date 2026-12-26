# Character pack

The five source characters are in `CharacterPack.blend`. Their Unity-ready exports are in `Assets/Characters/FBX/`, with a lineup preview at `Assets/Characters/CharacterLineup.png`.

The figures are stylized, modular anime-inspired characters. Each FBX contains one skinned mesh and a named humanoid armature (`Hips`, `Spine`, `Chest`, `Neck`, `Head`, arms, hands, legs, and feet). The mesh parts use rigid weights per body section, with overlapping forms to keep the stylized joints readable during motion. The Unity editor importer sets these FBX files to Humanoid and creates an Avatar automatically.

The pack follows the five supplied portraits: green uniform and rose glasses; orange/rust hooded parka; glasses and the portrait's filter-inspired muzzle; black shirt with a trident-inspired mark; and a long-haired dark-coat character. The cigarette and photographic background were not modeled.

To regenerate the FBX files and preview, run `Tools/generate_character_pack.py` from Blender 4.5 or later. These are animation-ready stylized models, not photorealistic scans; facial expressions and individual finger controls are not rigged.
