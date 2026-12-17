#!/bin/bash
set -eu
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
for entry in 'KERNEL32 ExitProcess GetCommandLineW GetModuleFileNameW lstrcpyW lstrcatW lstrlenW CreateDirectoryW DeleteFileW CopyFileW CreateFileW WriteFile CloseHandle' 'ADVAPI32 RegCreateKeyW RegSetValueExW RegCloseKey RegDeleteKeyW' 'SHELL32 SHGetFolderPathW ShellExecuteW' 'USER32 MessageBoxW'; do
 set -- $entry
 lib=$1
 shift
 printf 'LIBRARY %s.dll\nEXPORTS\n' "$lib" > "$tmp/lib.def"
 printf '%s\n' "$@" >> "$tmp/lib.def"
 printf '.global %s\n%s: ret\n' $(for f in "$@"; do echo "$f $f"; done) | as -o "$tmp/stub.o"
 ld -mi386pep --dll -e 0 "$tmp/stub.o" "$tmp/lib.def" --out-implib "$tmp/$lib.a" -o "$tmp/stub.dll"
done
gcc -Os -mabi=ms -mno-red-zone -fshort-wchar -fno-ident -fno-stack-protector -fno-asynchronous-unwind-tables -fpie -ffreestanding -c setup.c -o "$tmp/app.o"
ld -mi386pep --no-insert-timestamp --subsystem windows -e start -s "$tmp/app.o" "$tmp"/*.a -o NovaInvoice-Setup-x64.exe
