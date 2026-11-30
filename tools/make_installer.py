# -*- coding: utf-8 -*-
"""Builds Install_Style_Guides.exe, the installer of the Style Guide plugin alone (Style Guide was
taken out of Install_Phils_tools.exe on 2026-11-30):

    python Style_Guide\\tools\\make_installer.py

1. Writes Style_Guide\\plugin\\Install-Plugin.ps1 and its .cmd files with the plugin file's
   checksum (make_installers.write_scripts), for a hand install.
2. Writes Installer\\PhilsToolsInstaller\\Bundle\\styleguide.zip: the plugin, its user guide and a
   manifest in the format of Install_Phils_tools.exe's bundle (make_bundle.plugin_lines).
3. Writes the change log Install_Style_Guides_ChangeLog.txt, _sp.txt, _fr.txt from
   installer_text.py (make_changelog.build). It stops when the newest entry of the installer or
   of the plugin is not the current version.
4. Builds the installer program a second time with /p:Product=StyleGuide (compile symbol
   STYLEGUIDE: its own names and version, only this bundle).
5. Copies Install_Style_Guides.exe, the user guide and the change logs into Style_Guide\\installer\\
   and into Dropbox\\ClaudeCode_Share\\Paratext_Plugins\\StyleGuide\\ (skipped when missing).

Run it after deploying a new plugin file (plugin\\StyleGuide\\StyleGuidePlugin.ptxplg).
"""
import datetime
import io
import os
import re
import shutil
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
TOOL_DIR = os.path.dirname(HERE)
REPO = os.path.dirname(TOOL_DIR)
PROJECT = os.path.join(REPO, "Installer", "PhilsToolsInstaller")
BUNDLE = os.path.join(PROJECT, "Bundle", "styleguide.zip")
EXE_NAME = "Install_Style_Guides.exe"
OUT_DIR = os.path.join(TOOL_DIR, "installer")
SHARE_DIR = os.path.join(os.environ.get("USERPROFILE", ""), "Dropbox", "ClaudeCode_Share", "Paratext_Plugins", "StyleGuide")
GUIDE = os.path.join(TOOL_DIR, "plugin", "StyleGuide_UserGuide.rtf")
CHANGELOGS = [("en", "Install_Style_Guides_ChangeLog.txt"),
              ("es", "Install_Style_Guides_ChangeLog_sp.txt"),
              ("fr", "Install_Style_Guides_ChangeLog_fr.txt")]
MSBUILD = r"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe"

sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(REPO, "tools", "plugin_installer"))
sys.path.insert(0, os.path.join(REPO, "tools", "phils_installer"))
import installer_text as T  # noqa: E402
import make_installers  # noqa: E402
import make_bundle  # noqa: E402
import make_changelog  # noqa: E402


def plugin_version():
    text = io.open(os.path.join(TOOL_DIR, "StyleGuidePlugin", "Strings.cs"), encoding="utf-8-sig").read()
    return re.search(r'ToolVersion = "([^"]+)"', text).group(1)


def installer_version():
    text = io.open(os.path.join(PROJECT, "Strings.cs"), encoding="utf-8-sig").read()
    return re.search(r'StyleGuideToolVersion = "([^"]+)"', text).group(1)


def main():
    version = plugin_version()
    problems = []
    if T.INSTALLER[0][0] != installer_version():
        problems.append("installer: newest entry %s, current version %s" % (T.INSTALLER[0][0], installer_version()))
    if T.PLUGIN_ENTRIES[0][0] != version:
        problems.append("Style Guide: newest entry %s, current version %s" % (T.PLUGIN_ENTRIES[0][0], version))
    if problems:
        raise SystemExit("installer_text.py is out of date:\n  " + "\n  ".join(problems))

    # 1. The hand-install scripts, with the plugin file's checksum.
    rel, name, folder, plugin, exe = T.TOOL
    make_installers.write_scripts(rel, name, folder, plugin, exe)

    # 2. The bundle: only Style Guide.
    entries = {}

    def add(entry, data):
        entries[entry] = data
        return make_bundle.sha(data)
    lines = make_bundle.plugin_lines(T.KEY, rel, folder, plugin, exe, T.PLUGIN[1], version, add)
    make_bundle.write_bundle(BUNDLE, lines, entries)
    print("wrote %s (Style Guide %s, %d files)" % (os.path.relpath(BUNDLE, REPO), version, len(entries)))

    # 3. The change logs.
    if not os.path.isdir(OUT_DIR):
        os.makedirs(OUT_DIR)
    today = datetime.date.today()
    for lang, fname in CHANGELOGS:
        text = make_changelog.build(lang, {T.KEY: version}, today, labels=T.LABELS, installer=T.INSTALLER,
                                    plugins={T.KEY: T.PLUGIN_ENTRIES}, plugin_texts=[T.PLUGIN])
        with io.open(os.path.join(OUT_DIR, fname), "w", encoding="utf-8-sig", newline="") as f:
            f.write(text)

    # 4. The program.
    subprocess.check_call([sys.executable, os.path.join(REPO, "tools", "phils_installer", "asciify_cs.py")])
    subprocess.check_call([MSBUILD, os.path.join(PROJECT, "PhilsToolsInstaller.csproj"),
                           "/p:Configuration=Release", "/p:Product=StyleGuide", "/v:minimal", "/nologo"])

    # 5. The folder handed out: the program, the plugin's user guide and the change logs.
    shutil.copyfile(os.path.join(PROJECT, "bin", "StyleGuide", EXE_NAME), os.path.join(OUT_DIR, EXE_NAME))
    shutil.copyfile(GUIDE, os.path.join(OUT_DIR, os.path.basename(GUIDE)))
    files = [EXE_NAME, os.path.basename(GUIDE)] + [f for _, f in CHANGELOGS]
    print("wrote %s: %s" % (os.path.relpath(OUT_DIR, REPO), ", ".join(files)))
    share_parent = os.path.dirname(SHARE_DIR)
    if os.path.isdir(share_parent):
        if not os.path.isdir(SHARE_DIR):
            os.makedirs(SHARE_DIR)
        for f in files:
            shutil.copyfile(os.path.join(OUT_DIR, f), os.path.join(SHARE_DIR, f))
        print("copied to", SHARE_DIR)
    else:
        print("shared folder not found, not copied:", share_parent)


if __name__ == "__main__":
    main()
