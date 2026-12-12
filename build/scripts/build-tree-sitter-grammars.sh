#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
lock_file="$repo_root/build/grammars/grammars.json"
output_root="$repo_root/src/engine/ChangeLens.Infrastructure/Analysis/Symbols/Grammars/runtimes"
readonly zig_version="0.17.1"
work_dir="$(mktemp -d)"
trap 'rm -rf "$work_dir"' EXIT

python3 - "$lock_file" "$work_dir/entries.tsv" "$zig_version" <<'PY'
import json
import re
import sys

with open(sys.argv[1], encoding="utf-8") as source:
    lock = json.load(source)

if lock.get("ziglangVersion") != sys.argv[3]:
    raise SystemExit("grammar lock ziglangVersion must match the pinned build script version")

with open(sys.argv[2], "w", encoding="utf-8") as output:
    for grammar in lock["grammars"]:
        commit = grammar["commit"]
        if not re.fullmatch(r"[0-9a-f]{40}", commit):
            raise SystemExit(f"{grammar['name']}: commit must be a full lowercase SHA")
        if grammar["abi"] not in range(13, 16):
            raise SystemExit(f"{grammar['name']}: unsupported parser ABI {grammar['abi']}")
        if grammar["license"] != "MIT":
            raise SystemExit(f"{grammar['name']}: unsupported SPDX license {grammar['license']}")
        print("\t".join(str(grammar[key]) for key in (
            "name", "repository", "commit", "subdirectory", "license", "abi"
        )), file=output)
PY

while IFS=$'\t' read -r name repository commit subdirectory license expected_abi; do
  source_dir="$work_dir/$name"
  git -C "$work_dir" init -q "$name"
  git -C "$source_dir" remote add origin "$repository"
  git -C "$source_dir" fetch -q --depth 1 origin "$commit"
  git -C "$source_dir" checkout -q --detach FETCH_HEAD
  if [[ ! -f "$source_dir/LICENSE" || "$license" != "MIT" ]]; then
    echo "$name: expected an upstream MIT LICENSE file" >&2
    exit 1
  fi

  grammar_dir="$source_dir/$subdirectory"
  parser="$grammar_dir/src/parser.c"
  scanner="$grammar_dir/src/scanner.c"
  if [[ ! -f "$scanner" ]]; then
    scanner="$grammar_dir/src/scanner.cc"
  fi
  actual_abi="$(sed -n 's/^#define LANGUAGE_VERSION \([0-9][0-9]*\)$/\1/p' "$parser" | head -n 1)"
  if [[ "$actual_abi" != "$expected_abi" ]]; then
    echo "$name: expected ABI $expected_abi, found $actual_abi" >&2
    exit 1
  fi

  build_dir="$work_dir/build-$name"
  mkdir -p "$build_dir/osx-arm64" "$build_dir/win-x64"
  for target in osx-arm64 win-x64; do
    if [[ "$target" == osx-arm64 ]]; then
      clang -arch arm64 -O2 -g0 -fPIC -I"$grammar_dir/src" -c "$parser" -o "$build_dir/$target/parser.o"
      linker=clang
      if [[ -f "$scanner" ]]; then
        if [[ "$scanner" == *.cc ]]; then
          clang++ -arch arm64 -O2 -g0 -fPIC -I"$grammar_dir/src" -c "$scanner" -o "$build_dir/$target/scanner.o"
          linker=clang++
        else
          clang -arch arm64 -O2 -g0 -fPIC -I"$grammar_dir/src" -c "$scanner" -o "$build_dir/$target/scanner.o"
        fi
      fi
      "$linker" -arch arm64 -dynamiclib -O2 "$build_dir/$target"/*.o \
        -Wl,-install_name,"@rpath/libtree-sitter-$name.dylib" \
        -o "$build_dir/$target/libtree-sitter-$name.dylib"
    else
      uv run --no-project --python 3.13 --with "ziglang==$zig_version" python -m ziglang cc \
        -target x86_64-windows-gnu -O2 -g0 -I"$grammar_dir/src" -c "$parser" -o "$build_dir/$target/parser.o"
      linker=(uv run --no-project --python 3.13 --with "ziglang==$zig_version" python -m ziglang cc -target x86_64-windows-gnu)
      if [[ -f "$scanner" ]]; then
        if [[ "$scanner" == *.cc ]]; then
          uv run --no-project --python 3.13 --with "ziglang==$zig_version" python -m ziglang c++ \
            -target x86_64-windows-gnu -O2 -g0 -I"$grammar_dir/src" -c "$scanner" -o "$build_dir/$target/scanner.o"
          linker=(uv run --no-project --python 3.13 --with "ziglang==$zig_version" python -m ziglang c++ -target x86_64-windows-gnu)
        else
          uv run --no-project --python 3.13 --with "ziglang==$zig_version" python -m ziglang cc \
            -target x86_64-windows-gnu -O2 -g0 -I"$grammar_dir/src" -c "$scanner" -o "$build_dir/$target/scanner.o"
        fi
      fi
      "${linker[@]}" -shared -O2 -g0 -s "$build_dir/$target"/*.o \
        -Wl,--export-all-symbols -o "$build_dir/$target/tree-sitter-$name.dll"
      python3 - "$build_dir/$target/tree-sitter-$name.dll" <<'PY'
import struct
import sys

with open(sys.argv[1], "r+b") as dll:
    dll.seek(0x3C)
    pe_header = struct.unpack("<I", dll.read(4))[0]
    dll.seek(pe_header + 8)
    dll.write(b"\0\0\0\0")
PY
    fi
  done

done < "$work_dir/entries.tsv"

while IFS=$'\t' read -r name _; do
  build_dir="$work_dir/build-$name"
  license_file="$work_dir/$name/LICENSE"
  for target in osx-arm64 win-x64; do
    target_dir="$output_root/$target/native"
    mkdir -p "$target_dir"
    if [[ "$target" == osx-arm64 ]]; then
      cp "$build_dir/$target/libtree-sitter-$name.dylib" "$target_dir/"
    else
      cp "$build_dir/$target/tree-sitter-$name.dll" "$target_dir/"
    fi
    cp "$license_file" "$target_dir/tree-sitter-$name.LICENSE"
  done
done < "$work_dir/entries.tsv"
