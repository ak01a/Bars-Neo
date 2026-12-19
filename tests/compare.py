"""Run locally. Prints aggregate counts only. No reference code is copied."""
import argparse
import hashlib
import json
import pathlib
import re
import struct

parser = argparse.ArgumentParser()
parser.add_argument("archive", type=pathlib.Path)
parser.add_argument("old", type=pathlib.Path, nargs="+")
args = parser.parse_args()
root = pathlib.Path(__file__).resolve().parents[1]
suffixes = {".js", ".cs", ".html", ".css", ".ps1", ".rs", ".ts", ".xaml"}
def parts(content):
    text = content.decode("utf-8-sig", errors="replace")
    tokens = re.findall(r"[A-Za-z_$][\w$]*|\d+|[^\s]", text)
    return tokens
def fingerprint(tokens):
    return hashlib.sha256(" ".join(tokens).encode()).digest()
def samples(tokens):
    for i in range(len(tokens) - 39):
        yield fingerprint(tokens[i:i + 40])
new = {}
for folder in ["src","packaging"]:
    for file in (root / folder).glob("*.cs"):
        new[file.name] = file.read_bytes()
new["build.ps1"] = (root / "build.ps1").read_bytes()
exact = set(map(lambda b: hashlib.sha256(b).digest(),new.values()))
chunks = set(x for b in new.values() for x in samples(parts(b)))
def report(name,items):
    count = same = matching = 0
    for item in items:
        count += 1
        same += hashlib.sha256(item).digest() in exact
        matching += any(x in chunks for x in samples(parts(item)))
    print(name,count,"reference files,",same,"exact,",matching,"with a matching 40-token window")
def walk(node, prefix=""):
    for k, v in node["files"].items():
        if k == "node_modules":
            continue
        if "files" in v:
            yield from walk(v, prefix+k+"/")
        elif "offset" in v and pathlib.Path(k).suffix in suffixes:
            stream.seek(8+size+int(v["offset"]))
            yield stream.read(v["size"])
print(len(new),"Neo files")
with args.archive.open("rb") as stream:
    _, size, _, length = struct.unpack("<4I", stream.read(16))
    report("Weyv",walk(json.loads(stream.read(length))))
for path in args.old:
    assert (path/"src").exists()
    report(path.name,(f.read_bytes() for f in path.rglob("*") if f.is_file()
        and f.suffix in suffixes and not set(f.parts)&{"node_modules","target",".git"}))
