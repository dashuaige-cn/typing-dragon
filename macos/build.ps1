<#
.SYNOPSIS
Cross-builds the macOS 11+ universal app from Windows and packages a ZIP.
.PARAMETER ZigPath
Path to Zig 0.15.2.
.PARAMETER SdkPath
Path to an extracted macOS 14.5 SDK with its framework header aliases available.
.PARAMETER PythonPath
Path to Python 3, used to combine Mach-O slices and preserve permissions in the ZIP.
.PARAMETER CodesignPath
Optional path to rcodesign, used to ad hoc sign the app bundle.
#>
param(
    [Parameter(Mandatory)][string]$ZigPath,
    [Parameter(Mandatory)][string]$SdkPath,
    [string]$PythonPath = 'python',
    [string]$CodesignPath,
    [string]$ReleaseRoot = "$PSScriptRoot/../../outputs"
)

$ErrorActionPreference = 'Stop'
$zig = (Get-Command $ZigPath).Source
$python = (Get-Command $PythonPath).Source
$sdk = (Resolve-Path -LiteralPath $SdkPath).Path
$signer = if ($CodesignPath) { (Get-Command $CodesignPath).Source } else { '-' }
$frameworks = Join-Path $sdk 'System/Library/Frameworks'
$tempDirectory = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd([IO.Path]::DirectorySeparatorChar)
$work = New-Item -ItemType Directory -Path (Join-Path $tempDirectory "typing-dragon-$([guid]::NewGuid())")

try {
    foreach ($target in @('aarch64-macos.11.0', 'x86_64-macos.11.0')) {
        & $zig cc -target $target --sysroot $sdk -isystem "$sdk/usr/include" `
            -iframework $frameworks -F $frameworks -O2 -fobjc-arc `
            -framework AppKit -framework Foundation -framework CoreFoundation -framework CoreGraphics `
            '-Wl,-dead_strip' '-Wl,-headerpad,100' "$PSScriptRoot/main.m" "$PSScriptRoot/Input.c" -o "$($work.FullName)/$target"
        if ($LASTEXITCODE -ne 0) { throw "Compilation failed for $target" }
    }

    $release = [IO.Path]::GetFullPath($ReleaseRoot)
    @"
from pathlib import Path
import plistlib, shutil, stat, struct, subprocess, sys, zipfile

source, work, output = map(Path, sys.argv[1:4])
signer = sys.argv[4]
info_file = source / "Info.plist"
info = plistlib.loads(info_file.read_bytes())
name = info["CFBundleName"]
release = work / (name + "-Mac")
app = release / (name + ".app")
contents = app / "Contents"
executable = contents / "MacOS" / info["CFBundleExecutable"]
executable.parent.mkdir(parents=True)

# The universal header uses big-endian values. Align slices to 16 KiB.
targets = (("aarch64-macos.11.0", 0x0100000C), ("x86_64-macos.11.0", 0x01000007))
alignment = 1 << 14
header = bytearray(struct.pack(">II", 0xCAFEBABE, len(targets)))
slices = []
offset = alignment
for target, expected_cpu in targets:
    data = (work / target).read_bytes()
    magic, cpu, cpu_subtype, filetype = struct.unpack_from("<4I", data)
    if (magic, cpu, filetype) != (0xFEEDFACF, expected_cpu, 2):
        raise ValueError(f"Unexpected executable format for {target}")
    header.extend(struct.pack(">5I", cpu, cpu_subtype, offset, len(data), 14))
    slices.append((offset, data))
    offset = (offset + len(data) + alignment - 1) // alignment * alignment

with executable.open("wb") as file:
    file.write(header)
    for offset, data in slices:
        file.seek(offset)
        file.write(data)
executable.chmod(0o755)
shutil.copy2(info_file, contents)
shutil.copytree(source / "Resources", contents / "Resources")
for readme in source.glob("*.txt"):
    shutil.copy2(readme, release)
if signer != "-":
    subprocess.run([signer, "sign", app], check=True)
    if not (contents / "_CodeSignature" / "CodeResources").is_file():
        raise ValueError("Bundle signing did not produce CodeResources")

archive = work / (release.name + ".zip")
with zipfile.ZipFile(archive, "w", compression=zipfile.ZIP_DEFLATED) as zip_file:
    for path in sorted(release.rglob("*")):
        if path.is_file():
            entry = zipfile.ZipInfo.from_file(path, path.relative_to(work).as_posix())
            entry.create_system = 3
            mode = 0o755 if path == executable else 0o644
            entry.external_attr = (stat.S_IFREG | mode) << 16
            zip_file.writestr(entry, path.read_bytes(), compress_type=zipfile.ZIP_DEFLATED)
with zipfile.ZipFile(archive) as zip_file:
    entry = zip_file.getinfo(executable.relative_to(work).as_posix())
    if zip_file.testzip() or (entry.external_attr >> 16 & 0o777) != 0o755:
        raise ValueError("ZIP failed integrity or executable permission checks")

output.mkdir(parents=True, exist_ok=True)
shutil.copytree(release, output / release.name, dirs_exist_ok=True)
shutil.copy2(archive, output)
print(output / archive.name)
"@ | & $python -X utf8 - $PSScriptRoot $work.FullName $release $signer
    if ($LASTEXITCODE -ne 0) { throw 'App packaging failed' }
} finally {
    $workPath = (Resolve-Path -LiteralPath $work.FullName).Path
    if ((Split-Path -Parent $workPath) -eq $tempDirectory -and (Split-Path -Leaf $workPath) -like 'typing-dragon-*') {
        Remove-Item -LiteralPath $workPath -Recurse -Force
    }
}
