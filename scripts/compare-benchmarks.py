#!/usr/bin/env python3
"""Compare two BenchmarkDotNet JSON reports for the per-PR delta gate (#245).

Usage: compare-benchmarks.py <base-report.json> <head-report.json> <output.md>

Exit codes:
  0 - no gated regression (advisory time flags may still appear in the table)
  1 - gated regression: a benchmark allocates > +50% of base, or allocates at all where
      base allocated 0 B; or base and head share no benchmark name (a wholesale rename
      compares nothing, so it fails like a regression; the label accepts it when intended)
  2 - broken measurement, nothing can be judged: the head or base report has no
      benchmarks, or a compared benchmark has no allocation data (MemoryDiagnoser
      dropped). The table is still written; the label cannot waive this.

Policy (matches Log-Compressor's fleet-validated pr-benchmarks.yaml): allocated
bytes per operation are deterministic managed-heap numbers, so they gate HARD
at +50%. Wall-clock on a shared GitHub-hosted runner is too noisy to fail a PR
on, so time deltas past +20% are flagged in the table but never fail the run.

A zero baseline has no ratio, so it is gated on its own: this library's methods allocate
nothing (Tests.Unit's AllocationTests asserts 0 B for each), and any growth from 0 B is a
regression. ETL-Transformers' comparator counts 0 B -> N B the same way. New benchmarks
(absent from base) are listed but not gated.
"""
import json
import sys

ALLOC_GATE = 1.50   # fail when head allocates > 150% of base
TIME_FLAG = 1.20    # advisory marker when head is > 120% of base wall-clock


def load(path):
    with open(path, encoding="utf-8-sig") as f:
        report = json.load(f)
    cases = {}
    for b in report.get("Benchmarks", []):
        name = b.get("FullName") or b.get("DisplayInfo")
        stats = b.get("Statistics") or {}
        memory = b.get("Memory") or {}
        cases[name] = {
            "mean_ns": stats.get("Mean"),
            "alloc_b": memory.get("BytesAllocatedPerOperation"),
        }
    return cases


def fmt_ns(ns):
    if ns is None:
        return "-"
    for unit, div in (("s", 1e9), ("ms", 1e6), ("us", 1e3)):
        if ns >= div:
            return f"{ns / div:,.2f} {unit}"
    return f"{ns:,.0f} ns"


def fmt_b(b):
    return "-" if b is None else f"{b:,.0f} B"


def ratio(head, base):
    if head is None or base is None or base == 0:
        return None
    return head / base


def alloc_failure(short, b_alloc, h_alloc):
    """The gate message for one compared benchmark, or None when it passes."""
    if b_alloc == 0:
        if h_alloc > 0:
            return f"{short}: allocates {fmt_b(h_alloc)} where base allocated 0 B"
        return None
    a_ratio = h_alloc / b_alloc
    if a_ratio > ALLOC_GATE:
        return f"{short}: allocations ×{a_ratio:.2f} (gate ×{ALLOC_GATE})"
    return None


def main():
    base_path, head_path, out_path = sys.argv[1], sys.argv[2], sys.argv[3]
    base, head = load(base_path), load(head_path)

    rows = []
    gate_failures = []
    broken = []
    no_overlap = None
    if not head:
        broken.append("the HEAD report has no benchmarks (filter matched nothing, or the benchmarks were removed)")
    if not base:
        broken.append("the base report has no benchmarks")
    if head and base and not set(base) & set(head):
        no_overlap = "base and HEAD share no benchmark name, so nothing was compared"
        gate_failures.append(no_overlap)
    for name in sorted(head):
        h, b = head[name], base.get(name)
        short = name.split(".")[-1]
        if b is None:
            rows.append(f"| {short} | new | {fmt_ns(h['mean_ns'])} | new | {fmt_b(h['alloc_b'])} | 🆕 |")
            continue

        t_ratio = ratio(h["mean_ns"], b["mean_ns"])
        marks = []
        if h["alloc_b"] is None or b["alloc_b"] is None:
            marks.append("❌ no alloc data")
            broken.append(f"{short}: no allocation data ({'HEAD' if h['alloc_b'] is None else 'base'}); was MemoryDiagnoser dropped?")
        else:
            failure = alloc_failure(short, b["alloc_b"], h["alloc_b"])
            if failure:
                marks.append("❌ alloc " + ("new" if b["alloc_b"] == 0 else f"×{h['alloc_b'] / b['alloc_b']:.2f}"))
                gate_failures.append(failure)
        if t_ratio is not None and t_ratio > TIME_FLAG:
            marks.append(f"⚠️ time ×{t_ratio:.2f} (advisory)")
        if not marks:
            marks.append("✅")

        rows.append(
            f"| {short} | {fmt_ns(b['mean_ns'])} | {fmt_ns(h['mean_ns'])}"
            f" | {fmt_b(b['alloc_b'])} | {fmt_b(h['alloc_b'])} | {' '.join(marks)} |"
        )

    removed = sorted(set(base) - set(head))
    lines = [
        "<!-- pr-benchmarks -->",
        "## Benchmark delta (base vs HEAD)",
        "",
        "| Benchmark | Base time | HEAD time | Base alloc | HEAD alloc | Verdict |",
        "|---|---|---|---|---|---|",
        *rows,
    ]
    if removed:
        lines += ["", "Removed vs base: " + ", ".join(n.split(".")[-1] for n in removed)]
    if broken:
        lines += ["", "**Not judged - broken measurement:**", *(f"- {m}" for m in broken)]
    elif no_overlap:
        lines += ["", f"**{no_overlap[0].upper()}{no_overlap[1:]}.** If the benchmarks were renamed on purpose,"
                  " label the PR `perf-impact-acknowledged`."]
    lines += [
        "",
        f"Gate: allocations > ×{ALLOC_GATE}, or any allocation where base had 0 B, fail (deterministic);"
        f" time > ×{TIME_FLAG} is advisory only"
        " (shared-runner wall-clock noise). Label the PR `perf-impact-acknowledged` to accept a flagged"
        " allocation change.",
    ]

    with open(out_path, "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")

    if broken:
        print("BROKEN MEASUREMENT:")
        for m in broken:
            print("  " + m)
        return 2

    if gate_failures:
        print("ALLOCATION GATE FAILED:")
        for g in gate_failures:
            print("  " + g)
        return 1

    print("No gated regressions.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
