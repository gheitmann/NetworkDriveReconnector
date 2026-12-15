# -*- coding: utf-8 -*-
"""NetworkDriveReconnector: MPCleaner-Vorlagen auf das neue Plugin umschreiben."""
import re

base = r"C:\OpenCode\NetworkDriveReconnector"
s = open(base + r"\packaging\sections.xml", encoding="utf-8").read().replace("MPCleaner", "NetworkDriveReconnector")
open(base + r"\packaging\sections.xml", "w", encoding="utf-8").write(s)

p = base + r"\tools\build_template.py"
t = open(p, encoding="utf-8").read()
t = t.replace('"MPCleaner 1.1.1 (MP 1.39)"', '"NetworkDriveReconnector 0.5.999 (MP 1.39)"')
t = t.replace('6e2b9c41-0d7a-4f53-8b16-5a9d3e7c2f08', '9a7b6c5d-4e3f-4a2b-8c1d-2e3f4a5b6c7d')
t = t.replace('VERSION = (1, 1, 1, 0)', 'VERSION = (0, 5, 999, 0)')
t = t.replace('https://forum.team-mediaportal.com/threads/mpcleaner-plugin-to-delete-images-from-your-thumbs-folder-that-are-no-longer-in-use.108953', '')
t = t.replace('https://github.com/gheitmann/MPCleaner', 'https://github.com/gheitmann/NetworkDriveReconnector')
t = t.replace('"m3rcury; 1.39 port by gheitmann"', '"FreakyJ; 1.39 rebuild by gheitmann"')
t = t.replace('"MPCleaner: 1.1.1 targets MediaPortal 1.39. Other MP1 releases are unverified."',
              '"NetworkDriveReconnector 0.5.999 targets MediaPortal 1.39. Other MP1 releases are unverified."')
t = t.replace('msg = "MPCleaner 1.1.1 targets MediaPortal 1.39. Other MP1 releases are unverified."',
              'msg = "NetworkDriveReconnector 0.5.999 targets MediaPortal 1.39. Other MP1 releases are unverified."')
t = t.replace('"mpcleaner,database,sqlite,maintenance"', '"network,drives,mapping,reconnect"')
t = t.replace('"MPCleaner process plugin"', '"NetworkDriveReconnector process plugin"')

# Beschreibungen ersetzen
t = re.sub(r'ET\.SubElement\(general, "ExtensionDescription"\)\.text = \(.*?\)\n',
           'ET.SubElement(general, "ExtensionDescription").text = (\n'
           '        "Process plugin that reconnects mapped network drives when MediaPortal starts "\n'
           '        "(WNetAddConnection2, optional per-drive credentials). Setup dialog in MediaPortal "\n'
           '        "Configuration. MediaPortal 1.39 rebuild of Network Drive Reconnector 0.5 (FreakyJ).")\n',
           t, flags=re.S)
t = re.sub(r'ET\.SubElement\(general, "VersionDescription"\)\.text = \(.*?\)\n',
           'ET.SubElement(general, "VersionDescription").text = (\n'
           '        "0.5.999: clean rebuild for MediaPortal 1.39 (the original 0.5 has no source). Process plugin, "\n'
           '        "AnyCPU, .NET 4.7.2. Verified in the 1.39 x64 and x86 clients: loaded as process plugin, "\n'
           '        "Start() calls WNetAddConnection2 per configured drive and logs the result.")\n',
           t, flags=re.S)
open(p, "w", encoding="utf-8").write(t)

q = base + r"\tools\package.py"
u = open(q, encoding="utf-8").read()
u = u.replace("Create the MPCleaner .mpe1", "Create the NetworkDriveReconnector .mpe1")
u = u.replace("MPCleaner-1.1.1.0-MP139.mpe1", "NetworkDriveReconnector-0.5.999-MP139.mpe1")
open(q, "w", encoding="utf-8").write(u)

for name in ("build_template.py", "package.py", "sections.xml"):
    path = base + "\\" + (r"packaging\sections.xml" if name == "sections.xml" else "tools\\" + name)
    txt = open(path, encoding="utf-8").read()
    print(name, "MPCleaner-Reste:", txt.count("MPCleaner") + txt.count("mpcleaner"))
print("msg-Zeile:", [l for l in t.splitlines() if 'targets MediaPortal' in l][:1])
