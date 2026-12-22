#!/usr/bin/env python3
"""Gives every file and folder under Assets a .meta with a steady id, so that Unity never makes up new ones. Run after adding files."""
import hashlib, os
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets")
made = 0
for folder, folders, files in os.walk(root):
    for name in folders + files:
        if name.endswith(".meta") or name.startswith("."):
            continue
        path = os.path.join(folder, name)
        if os.path.exists(path + ".meta"):
            continue
        rel = "Packs/Assets/" + os.path.relpath(path, root).replace(os.sep, "/")
        with open(path + ".meta", "w") as f:
            f.write("fileFormatVersion: 2\nguid: " + hashlib.md5(rel.encode()).hexdigest() + "\n" + ("folderAsset: yes\n" if os.path.isdir(path) else ""))
        made += 1
print(made, "made")
