#!/usr/bin/env python3
"""Build GiftHunt.rbxlx (a Roblox place file you can open in Roblox Studio) straight from roblox/src,
laid out the same way Rojo would (see default.project.json). No Rojo needed.

usage: python3 roblox/tools/build-place.py roblox/src roblox/GiftHunt.rbxlx
"""
import os
import sys
from xml.sax.saxutils import escape

ref = [0]


def referent():
    ref[0] += 1
    return "RBX%08X" % ref[0]


def cdata(text):
    return "<![CDATA[" + text.replace("]]>", "]]]]><![CDATA[>") + "]]>"


def item(cls, name, props="", children=""):
    return ('<Item class="%s" referent="%s"><Properties><string name="Name">%s</string>%s</Properties>%s</Item>\n'
            % (cls, referent(), escape(name), props, children))


def script_item(path):
    base = os.path.basename(path)
    with open(path, encoding="utf-8") as f:
        src = f.read()
    if base.endswith(".server.lua"):
        cls, name = "Script", base[: -len(".server.lua")]
    elif base.endswith(".client.lua"):
        cls, name = "LocalScript", base[: -len(".client.lua")]
    else:
        cls, name = "ModuleScript", base[: -len(".lua")]
    return item(cls, name, '<ProtectedString name="Source">%s</ProtectedString>' % cdata(src))


def folder_children(path):
    out = []
    for entry in sorted(os.listdir(path)):
        full = os.path.join(path, entry)
        if os.path.isdir(full):
            out.append(item("Folder", entry, children="".join(folder_children(full))))
        elif entry.endswith(".lua"):
            out.append(script_item(full))
    return out


def main(src, dst):
    parts = []
    parts.append(item("Workspace", "Workspace", '<bool name="StreamingEnabled">false</bool>'))
    parts.append(item("Lighting", "Lighting", '<token name="Technology">4</token>'))
    rs = os.path.join(src, "ReplicatedStorage", "GiftHunt")
    parts.append(item("ReplicatedStorage", "ReplicatedStorage",
                      children=item("Folder", "GiftHunt", children="".join(folder_children(rs)))))
    parts.append(item("ServerScriptService", "ServerScriptService",
                      children="".join(folder_children(os.path.join(src, "ServerScriptService")))))
    sps = os.path.join(src, "StarterPlayer", "StarterPlayerScripts")
    parts.append(item("StarterPlayer", "StarterPlayer",
                      children=item("StarterPlayerScripts", "StarterPlayerScripts", children="".join(folder_children(sps)))))
    xml = ('<roblox xmlns:xmime="http://www.w3.org/2005/05/xmlmime" '
           'xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" '
           'xsi:noNamespaceSchemaLocation="http://www.roblox.com/roblox.xsd" version="4">\n'
           '<Meta name="ExplicitAutoJoints">true</Meta>\n<External>null</External>\n<External>nil</External>\n'
           + "".join(parts) + "</roblox>\n")
    with open(dst, "w", encoding="utf-8", newline="\n") as f:
        f.write(xml)
    print("wrote %s (%d KB, %d items)" % (dst, len(xml) // 1024, ref[0]))


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
