#!/usr/bin/env python3
"""Compile project sources against the installed Unity reference assemblies.

This check does not launch the engine and does not replace a Unity Play Mode test.
Usage: python3 Tools/compile_check.py /path/to/Unity/Editor
"""
from pathlib import Path
import argparse
import subprocess
import tempfile

parser = argparse.ArgumentParser()
parser.add_argument("editor", type=Path, help="Directory containing the Unity executable")
args = parser.parse_args()
data = args.editor / "Data"
project = Path(__file__).resolve().parents[1]
compiler = next((data / "DotNetSdk/sdk").glob("*/Roslyn/bincore/csc.dll"))
dotnet = data / "NetCoreRuntime/dotnet"
references = [data / "NetStandard/ref/2.1.0/netstandard.dll", data / "Managed/UnityEngine.dll"]

with tempfile.TemporaryDirectory(prefix="signal-compile-") as folder:
    build = Path(folder)
    for mode in ["player", "editor"]:
        sources = list((project / "Assets/_Game/Scripts/Runtime").rglob("*.cs"))
        refs = references[:]
        options = ["-nologo", "-target:library", "-langversion:9", "-nostdlib+", "-warnaserror+"]
        if mode == "editor":
            sources += list((project / "Assets/_Game/Scripts/Editor").rglob("*.cs"))
            refs.append(data / "Managed/UnityEditor.dll")
            options.append("-define:UNITY_EDITOR,UNITY_STANDALONE_LINUX,UNITY_6000_6_OR_NEWER")
        options += ["-out:" + str(build / (mode + ".dll"))]
        options += ['-r:"' + str(item) + '"' for item in refs]
        options += ['"' + str(item) + '"' for item in sources]
        response = build / (mode + ".rsp")
        response.write_text("\n".join(options))
        subprocess.run([str(dotnet), str(compiler), "@" + str(response)], check=True)
        print(f"PASS: {mode} C# compilation ({len(sources)} source files)", flush=True)
