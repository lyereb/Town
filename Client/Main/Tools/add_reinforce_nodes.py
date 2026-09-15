#!/usr/bin/env python3
"""Add Reinforce prefab instances to all rooms in map unity scenes."""

import random
import re
import sys
from pathlib import Path

ENTRANCE_GUID = "7d4d692b9879bfc469f508408738251e"
REINFORCE_GUID = "d09c0fb31cbeed74eb62e224bda612f2"
REINFORCE_SOURCE = f"m_SourcePrefab: {{fileID: 100100000, guid: {REINFORCE_GUID}, type: 3}}"
TRANSFORM_TARGET = "5128458251478828940"
GAMEOBJECT_TARGET = "7792870733854761555"


def collect_file_ids(content: str) -> set[int]:
    return {int(m.group(1)) for m in re.finditer(r"^--- !u!\d+ &(\d+)", content, re.MULTILINE)}


def new_file_id(existing: set[int]) -> int:
    while True:
        candidate = random.randint(10**8, 2**63 - 1)
        if candidate not in existing:
            existing.add(candidate)
            return candidate


def parse_room_entrances(content: str) -> list[dict]:
    rooms = []
    for entrance_transform_id in re.findall(r"  _entrance: \{fileID: (\d+)\}", content):
        entrance_transform_id = int(entrance_transform_id)
        stripped = re.search(
            rf"--- !u!4 &{entrance_transform_id} stripped\nTransform:\n"
            rf"  m_CorrespondingSourceObject: {{fileID: {TRANSFORM_TARGET}, guid: {ENTRANCE_GUID}, type: 3}}\n"
            rf"  m_PrefabInstance: {{fileID: (\d+)}}\n",
            content,
        )
        if not stripped:
            raise RuntimeError(
                f"Missing stripped Entrance transform for fileID {entrance_transform_id}"
            )

        instance_id = int(stripped.group(1))
        prefab = re.search(
            rf"--- !u!1001 &{instance_id}\nPrefabInstance:\n"
            rf"(?:.*?\n)*?"
            rf"    m_TransformParent: {{fileID: (\d+)}}\n",
            content,
        )
        if not prefab:
            raise RuntimeError(
                f"Missing Entrance PrefabInstance for transform {entrance_transform_id}"
            )

        rooms.append(
            {
                "entrance_transform_id": entrance_transform_id,
                "entrance_instance_id": instance_id,
                "parent_id": int(prefab.group(1)),
            }
        )

    return rooms


def build_reinforce_prefab_block(instance_id: int, parent_id: int) -> str:
    return (
        f"--- !u!1001 &{instance_id}\n"
        f"PrefabInstance:\n"
        f"  m_ObjectHideFlags: 0\n"
        f"  serializedVersion: 2\n"
        f"  m_Modification:\n"
        f"    serializedVersion: 3\n"
        f"    m_TransformParent: {{fileID: {parent_id}}}\n"
        f"    m_Modifications:\n"
        f"    - target: {{fileID: {TRANSFORM_TARGET}, guid: {REINFORCE_GUID}, type: 3}}\n"
        f"      propertyPath: m_LocalPosition.x\n"
        f"      value: 0\n"
        f"      objectReference: {{fileID: 0}}\n"
        f"    - target: {{fileID: {TRANSFORM_TARGET}, guid: {REINFORCE_GUID}, type: 3}}\n"
        f"      propertyPath: m_LocalPosition.y\n"
        f"      value: 0\n"
        f"      objectReference: {{fileID: 0}}\n"
        f"    - target: {{fileID: {TRANSFORM_TARGET}, guid: {REINFORCE_GUID}, type: 3}}\n"
        f"      propertyPath: m_LocalPosition.z\n"
        f"      value: 0\n"
        f"      objectReference: {{fileID: 0}}\n"
        f"    - target: {{fileID: {TRANSFORM_TARGET}, guid: {REINFORCE_GUID}, type: 3}}\n"
        f"      propertyPath: m_LocalRotation.w\n"
        f"      value: 1\n"
        f"      objectReference: {{fileID: 0}}\n"
        f"    - target: {{fileID: {TRANSFORM_TARGET}, guid: {REINFORCE_GUID}, type: 3}}\n"
        f"      propertyPath: m_LocalRotation.x\n"
        f"      value: 0\n"
        f"      objectReference: {{fileID: 0}}\n"
        f"    - target: {{fileID: {TRANSFORM_TARGET}, guid: {REINFORCE_GUID}, type: 3}}\n"
        f"      propertyPath: m_LocalRotation.y\n"
        f"      value: 0\n"
        f"      objectReference: {{fileID: 0}}\n"
        f"    - target: {{fileID: {TRANSFORM_TARGET}, guid: {REINFORCE_GUID}, type: 3}}\n"
        f"      propertyPath: m_LocalRotation.z\n"
        f"      value: 0\n"
        f"      objectReference: {{fileID: 0}}\n"
        f"    - target: {{fileID: {TRANSFORM_TARGET}, guid: {REINFORCE_GUID}, type: 3}}\n"
        f"      propertyPath: m_LocalEulerAnglesHint.x\n"
        f"      value: 0\n"
        f"      objectReference: {{fileID: 0}}\n"
        f"    - target: {{fileID: {TRANSFORM_TARGET}, guid: {REINFORCE_GUID}, type: 3}}\n"
        f"      propertyPath: m_LocalEulerAnglesHint.y\n"
        f"      value: 0\n"
        f"      objectReference: {{fileID: 0}}\n"
        f"    - target: {{fileID: {TRANSFORM_TARGET}, guid: {REINFORCE_GUID}, type: 3}}\n"
        f"      propertyPath: m_LocalEulerAnglesHint.z\n"
        f"      value: 0\n"
        f"      objectReference: {{fileID: 0}}\n"
        f"    - target: {{fileID: {GAMEOBJECT_TARGET}, guid: {REINFORCE_GUID}, type: 3}}\n"
        f"      propertyPath: m_Name\n"
        f"      value: Reinforce\n"
        f"      objectReference: {{fileID: 0}}\n"
        f"    m_RemovedComponents: []\n"
        f"    m_RemovedGameObjects: []\n"
        f"    m_AddedGameObjects: []\n"
        f"    m_AddedComponents: []\n"
        f"  {REINFORCE_SOURCE}\n"
    )


def build_stripped_transform_block(transform_id: int, instance_id: int) -> str:
    return (
        f"--- !u!4 &{transform_id} stripped\n"
        f"Transform:\n"
        f"  m_CorrespondingSourceObject: {{fileID: {TRANSFORM_TARGET}, guid: {REINFORCE_GUID}, type: 3}}\n"
        f"  m_PrefabInstance: {{fileID: {instance_id}}}\n"
        f"  m_PrefabAsset: {{fileID: 0}}\n"
    )


def add_child_to_transform(content: str, parent_id: int, child_id: int) -> str:
    pattern = re.compile(
        rf"(--- !u!4 &{parent_id}\nTransform:\n(?:.*?\n)*?  m_Children:\n)((?:  - {{fileID: \d+}}\n)*)",
        re.MULTILINE,
    )

    def replacer(match: re.Match[str]) -> str:
        prefix = match.group(1)
        children = match.group(2)
        child_line = f"  - {{fileID: {child_id}}}\n"
        if child_line in children:
            return match.group(0)
        return prefix + children + child_line

    updated, count = pattern.subn(replacer, content, count=1)
    if count != 1:
        raise RuntimeError(f"Failed to add child {child_id} to parent transform {parent_id}")
    return updated


def wire_scene_obj_room(content: str, entrance_transform_id: int, reinforce_transform_id: int) -> str:
    pattern = re.compile(
        rf"(  _entrance: {{fileID: {entrance_transform_id}}})\n(  _roomRenderer:)",
        re.MULTILINE,
    )

    def replacer(match: re.Match[str]) -> str:
        return (
            f"{match.group(1)}\n"
            f"  _reinforce: {{fileID: {reinforce_transform_id}}}\n"
            f"{match.group(2)}"
        )

    updated, count = pattern.subn(replacer, content, count=1)
    if count != 1:
        raise RuntimeError(
            f"Failed to wire SceneObjRoom for entrance transform {entrance_transform_id}"
        )
    return updated


def process_scene(path: Path) -> None:
    content = path.read_text(encoding="utf-8")

    if REINFORCE_GUID in content:
        print(f"{path.name}: Reinforce already present, skipping.")
        return

    existing_ids = collect_file_ids(content)
    rooms = parse_room_entrances(content)
    if not rooms:
        raise RuntimeError(f"{path.name}: no SceneObjRoom entrances found")

    print(f"{path.name}: adding Reinforce to {len(rooms)} rooms")

    append_blocks = []
    for room in rooms:
        reinforce_instance_id = new_file_id(existing_ids)
        reinforce_transform_id = new_file_id(existing_ids)
        room["reinforce_instance_id"] = reinforce_instance_id
        room["reinforce_transform_id"] = reinforce_transform_id
        append_blocks.append(
            build_reinforce_prefab_block(reinforce_instance_id, room["parent_id"])
            + build_stripped_transform_block(reinforce_transform_id, reinforce_instance_id)
        )

    content = content.rstrip("\n") + "\n" + "".join(append_blocks)

    for room in rooms:
        content = wire_scene_obj_room(
            content,
            room["entrance_transform_id"],
            room["reinforce_transform_id"],
        )
        content = add_child_to_transform(
            content, room["parent_id"], room["reinforce_transform_id"]
        )

    path.write_text(content, encoding="utf-8", newline="\n")
    print(f"{path.name}: done.")


def main() -> int:
    root = Path(__file__).resolve().parents[1]
    scenes = [
        root / "Assets" / "Scene" / "Map" / "map_001.unity",
        root / "Assets" / "Scene" / "Map" / "map_002.unity",
    ]

    for scene in scenes:
        if not scene.exists():
            print(f"Missing scene: {scene}", file=sys.stderr)
            return 1
        process_scene(scene)

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
