#!/usr/bin/env python3
"""Run build_dino.sh over every base creature and summarise failures by cause.

    python3 scripts/batch_build.py [--only A,B,...] [--force] [--timeout 1800] [--no-list] [--jobs 8]

- The creature list comes from `ArkExtractor list --details --json` (regenerated unless
  --no-list), written to docs/creatures.json. Likely variants are excluded by the lister.
- Each creature's full build log goes to output/_batch/<name>.log; results accumulate in
  output/_batch/results.json, so an interrupted run resumes (--force rebuilds everything).
- Builds run in parallel (--jobs, default 8): each creature is independent (own output
  folder, own Blender/extractor processes); the extractor is built once up front.
- Summary: docs/batch_summary.md (and .json): pass/fail counts, failures grouped by
  failing step + normalised first error, and the gates each passing build skipped, since a
  skipped check is not a verified one.
"""
import argparse
import json
import os
import re
import subprocess
import sys
import threading
import time
from concurrent.futures import ThreadPoolExecutor
from collections import defaultdict

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
BATCH = os.path.join(ROOT, "output", "_batch")
RESULTS = os.path.join(BATCH, "results.json")
ENV = dict(os.environ, PATH=os.path.expanduser("~/.dotnet") + ":" + os.environ.get("PATH", ""))
BUILD_ENV = dict(ENV, ARK_SKIP_BUILD="1")  # built once by main(); never concurrently


def creature_list(regenerate):
    """The base creature list; when regenerated, the base creatures that appeared or left since
    the previous list are printed and returned (a new expansion shows up here)."""
    path = os.path.join(ROOT, "docs", "creatures.json")
    before = {c["path"].lower(): c["name"] for c in json.load(open(path)) if not c.get("variant")} \
        if os.path.exists(path) else {}
    if regenerate:
        print("listing creatures (discovery per creature)...", flush=True)
        subprocess.run(["dotnet", "run", "-c", "Release", "--no-build", "--", "list", "--details", "--json", path],
                       cwd=os.path.join(ROOT, "tools", "ArkExtractor"), env=ENV, check=True,
                       stdout=subprocess.DEVNULL)
    listed = json.load(open(path))
    after = {c["path"].lower(): c["name"] for c in listed if not c.get("variant")}
    changes = {"new": sorted(after[p] for p in after.keys() - before.keys()),
               "gone": sorted(before[p] for p in before.keys() - after.keys())} if regenerate and before else {}
    for k, names in changes.items():
        if names:
            print(f"{k} since the previous list ({len(names)}): {', '.join(names)}")
    return listed, changes


def analyse(log, code, seconds):
    steps = re.findall(r"^== (.+)$", log, re.M)
    failed = re.search(r"^FAILED: (.+)$", log, re.M)
    r = {"exit": code, "seconds": round(seconds), "lastStep": steps[-1] if steps else None}
    if code == 0:
        r["status"] = "pass"
    elif code == 124:
        r["status"] = "timeout"
    else:
        r["status"] = "fail"
        r["failure"] = failed.group(1) if failed else "no FAILED line"
        # first meaningful error line after the last step header
        tail = log[log.rfind("== "):] if steps else log
        err = next((ln.strip() for ln in tail.splitlines()
                    if re.search(r"ERROR|Exception|Error|SUSPECT|Traceback|error CS|not found|FAILED", ln)
                    and not ln.startswith("FAILED")), None)
        # more specific than the first matching line: the failing gate, or the exception
        # with the script line that raised it
        gate = re.search(r"^GATE FAIL: (.+)$", tail, re.M)
        tb = re.findall(r'^  File "[^"]*/([^/"]+)", line (\d+)', tail, re.M)
        exc = re.findall(r"^(\w+(?:Error|Exception|Exit)\w*: .+)$", tail, re.M)
        if gate:
            err = "GATE FAIL: " + gate.group(1)
        elif tb and exc:
            err = f"{exc[-1]} ({tb[-1][0]}:{tb[-1][1]})"
        r["error"] = err
    r["review"] = re.findall(r"^  review (.+)$", log, re.M)
    r["skipped"] = [ln for ln in re.findall(r"^(AIM .*skipped.*|.*no ASA region images.*|reference: .*)$", log, re.M)]
    r["warnings"] = re.findall(r"^WARNING (.+)$", log, re.M)
    r["notes"] = re.findall(r"^NOTE (.+)$", log, re.M)
    return r


def cause_key(r):
    """Group failures by step + error with names, numbers and paths stripped."""
    e = r.get("error") or ""
    e = re.sub(r"ShooterGame/\S+", "<path>", e)
    e = re.sub(r"/home/\S+", "<file>", e)
    e = re.sub(r"\b[A-Z][A-Za-z0-9]*[-_][A-Za-z0-9_-]+\b", "<name>", e)
    e = re.sub(r"\d+(\.\d+)?", "N", e)
    return f"{r.get('failure')} :: {e[:160]}"


def without_home(o):
    """Summary files go in git; keep the developer's home dir out of them."""
    home = os.path.expanduser("~")
    if isinstance(o, str):
        return o.replace(home, "~")
    if isinstance(o, list):
        return [without_home(x) for x in o]
    if isinstance(o, dict):
        return {k: without_home(v) for k, v in o.items()}
    return o


def summarise(results, creatures, changes=None):
    by = defaultdict(list)
    for name, r in results.items():
        if r["status"] != "pass":
            by[cause_key(r) if r["status"] == "fail" else "timeout"].append(name)
    passed = sorted(n for n, r in results.items() if r["status"] == "pass")
    skipped_aim = sorted(n for n in passed if any("AIM" in s for s in results[n]["skipped"]))
    no_ref = sorted(n for n in passed if any("no ASA region images" in s for s in results[n]["skipped"]))
    reviewed = sorted(n for n in passed if results[n]["review"])
    placeholder = sorted(n for n in passed if results[n].get("warnings"))
    unpainted = sorted(n for n in passed if results[n].get("notes"))
    lines = [
        "# Batch build summary",
        "",
        f"Generated {time.strftime('%Y-%m-%d %H:%M')} by `scripts/batch_build.py`; "
        f"{len(results)} of {len(creatures)} listed creatures run.",
        "",
        f"- **pass** (all gates): {len(passed)}",
        f"- **fail**: {sum(1 for r in results.values() if r['status'] == 'fail')}",
        f"- **timeout**: {sum(1 for r in results.values() if r['status'] == 'timeout')}",
        "",
        *([f"- **new base creatures since the previous list** ({len(changes['new'])}): {', '.join(changes['new'])}"]
          if changes and changes.get("new") else []),
        *([f"- **base creatures gone since the previous list** ({len(changes['gone'])}): {', '.join(changes['gone'])}"]
          if changes and changes.get("gone") else []),
        "",
        "Passing is not the same as correct: the gates check structure, motion and that each",
        "region recolours its own area. Region placement still needs the wiki sheet, and",
        "animation the contact sheet (HANDOFF.md, Verification discipline).",
        "",
        "## Failures by cause",
        "",
    ]
    for key, names in sorted(by.items(), key=lambda kv: -len(kv[1])):
        lines += [f"### {len(names)} × {key}", "", ", ".join(sorted(names)), ""]
    lines += [
        "## Passing builds with checks that could not run",
        "",
        f"- aim check skipped (no aim set or no head found): {len(skipped_aim)}: {', '.join(skipped_aim) or '-'}",
        f"- no wiki reference (regions not compared): {len(no_ref)}: {', '.join(no_ref) or '-'}",
        f"- review notes (one or two bones scaled, stretched or jumping): {len(reviewed)}: {', '.join(reviewed) or '-'}",
        f"- warnings (e.g. material without a base texture, flat placeholder): {len(placeholder)}: {', '.join(placeholder) or '-'}",
        f"- regions defined but painted in no mask: {len(unpainted)}: {', '.join(unpainted) or '-'}",
        "",
        "## Per creature",
        "",
        "| creature | status | step | error | s |",
        "|---|---|---|---|---|",
    ]
    for name in sorted(results):
        r = results[name]
        err = (r.get("error") or "").replace("|", "\\|")[:120]
        lines.append(f"| {name} | {r['status']} | {r.get('failure') or ''} | {err} | {r['seconds']} |")
    md = os.path.join(ROOT, "docs", "batch_summary.md")
    open(md, "w").write("\n".join(lines) + "\n")
    json.dump(without_home({"results": results, "causes": by}), open(os.path.join(ROOT, "docs", "batch_summary.json"), "w"), indent=1)
    return md, len(passed)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--only")
    ap.add_argument("--force", action="store_true")
    ap.add_argument("--timeout", type=int, default=1800)
    ap.add_argument("--no-list", action="store_true")
    ap.add_argument("--jobs", type=int, default=8)
    a = ap.parse_args()
    os.makedirs(BATCH, exist_ok=True)

    # build once, before listing (the listing runs the current discovery code); every
    # build_dino.sh run then skips its own build (ARK_SKIP_BUILD) so none run concurrently
    b = subprocess.run(["dotnet", "build", "-c", "Release"], cwd=os.path.join(ROOT, "tools", "ArkExtractor"),
                       env=ENV, capture_output=True, text=True)
    if b.returncode != 0 or "error CS" in b.stdout:
        print("\n".join(sorted({ln for ln in b.stdout.splitlines() if "error CS" in ln})) or b.stdout[-2000:])
        sys.exit("extractor build failed")
    listed, changes = creature_list(not a.no_list)
    # rows the lister labelled (abstract parent BPs found by --details) are not creatures
    creatures = [c for c in listed if not c.get("variant")]
    for c in listed:
        if c.get("variant"):
            print(f"excluded {c['name']}: {c['variant']}")
    results = json.load(open(RESULTS)) if os.path.exists(RESULTS) and not a.force else {}
    results = {n: r for n, r in results.items() if any(c["name"] == n for c in creatures)}
    todo = [c for c in creatures if "error" not in c]
    # discovery results always come from the current list: a creature that failed discovery
    # in an earlier run (older list) but discovers now must be built, not skipped as done
    results = {n: r for n, r in results.items() if r.get("failure") != "discovery"}
    for c in creatures:  # discovery failures are failures too
        if "error" in c:
            results[c["name"]] = {"status": "fail", "exit": None, "seconds": 0, "failure": "discovery",
                                  "error": c["error"], "review": [], "skipped": [], "warnings": []}
    if a.only:
        want = {x.lower() for x in a.only.split(",")}
        todo = [c for c in todo if c["name"].lower() in want or c["build"].lower() in want]

    todo = [c for c in todo if not (c["name"] in results and not a.force and not a.only)]
    lock = threading.Lock()
    done = [0]

    def build(c):
        name = c["name"]
        t0 = time.time()
        try:
            p = subprocess.run(["timeout", str(a.timeout), os.path.join(ROOT, "scripts", "build_dino.sh"), c["build"]],
                               cwd=ROOT, env=BUILD_ENV, capture_output=True, text=True, errors="replace")
            log, code = p.stdout + p.stderr, p.returncode
        except Exception as e:  # noqa: BLE001
            log, code = f"FAILED: batch runner: {e}", 1
        open(os.path.join(BATCH, f"{name}.log"), "w").write(log)
        r = analyse(log, code, time.time() - t0)
        with lock:
            results[name] = r
            json.dump(results, open(RESULTS, "w"), indent=1)
            done[0] += 1
            print(f"[{done[0]}/{len(todo)}] {name:30} {r['status']:7} {r.get('failure') or ''} {(r.get('error') or '')[:100]}", flush=True)

    t_all = time.time()
    with ThreadPoolExecutor(max_workers=max(1, a.jobs)) as pool:
        list(pool.map(build, todo))
    print(f"built {len(todo)} in {(time.time() - t_all) / 60:.1f} min with {a.jobs} jobs")

    md, passed = summarise(results, creatures, changes)
    print(f"\n{passed}/{len(results)} pass -> {md}")


if __name__ == "__main__":
    sys.exit(main())
