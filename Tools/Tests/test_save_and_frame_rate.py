"""Run the production slot and FPS code in a small host-side C# harness."""
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[2]
SCRIPTS = ROOT / "Assets/Scripts/Assembly-CSharp"


def main():
    default = Path.home() / "Unity/Hub/Editor/2023.1.20f1/Editor/Data"
    unity = Path(os.environ.get("YANSIM_UNITY_DATA", default))
    host = unity / "NetCoreRuntime"
    framework = next((host / "shared/Microsoft.NETCore.App").iterdir())
    newtonsoft = unity / "Managed/Newtonsoft.Json.dll"
    with tempfile.TemporaryDirectory() as directory:
        output = Path(directory)
        assembly = output / "Tests.dll"
        refs = [*framework.glob("*.dll"), newtonsoft]
        sources = [ROOT / "Tools/Tests/SaveAndFrameRateTests.cs",
                   SCRIPTS / "SaveSlotData.cs", SCRIPTS / "SaveLoadScript.cs", SCRIPTS / "FrameRateSettings.cs"]
        subprocess.run([host / "dotnet", unity / "DotNetSdkRoslyn/csc.dll", "-nologo",
                        "-nostdlib", f"-out:{assembly}", *[f"-r:{p}" for p in refs],
                        *sources], check=True)
        shutil.copy(newtonsoft, output)
        assembly.with_suffix(".runtimeconfig.json").write_text(json.dumps({
            "runtimeOptions": {"framework": {"name": "Microsoft.NETCore.App", "version": framework.name}}
        }))
        subprocess.run([host / "dotnet", assembly, output / "slot"], check=True)


if __name__ == "__main__":
    main()
