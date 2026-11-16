#!/usr/bin/env python3
"""Run two release players sequentially with identical probes and isolated save slots.

Linux CPU resident/PSS memory is sampled from the Unity process, not the launcher.
Startup is warm-cache wall time from process creation to a ready-title/room marker;
it includes intentional title/arrival delays. These are not cold boot or VRAM figures.
"""
import argparse
import csv
import json
import math
import statistics
import subprocess
import time
from pathlib import Path


def memory(pid):
    try:
        result = {}
        for line in Path(f'/proc/{pid}/smaps_rollup').read_text().splitlines():
            key, _, value = line.partition(':')
            if key in ('Rss', 'Pss', 'Private_Clean', 'Private_Dirty'):
                result[key] = int(value.split()[0]) * 1024
        return result
    except (OSError, ValueError):
        return {}


def run(executable, directory, label, index):
    stem = directory / f'{label}-{index}'
    report, log = stem.with_suffix('.txt'), stem.with_suffix('.log')
    started = time.monotonic()
    args = [str(executable), '-signal-render-probe', str(report),
            '-signal-save-profile', str(directory / f'profile-{label}-{index}'),
            '-logFile', str(log)]
    markers, samples = {}, []
    with stem.with_suffix('.stdout').open('w') as stream:
        player = subprocess.Popen(args, cwd='/tmp', stdout=stream, stderr=subprocess.STDOUT)
        try:
            while player.poll() is None:
                elapsed = time.monotonic() - started
                if elapsed > 180:
                    raise TimeoutError(f'{label}-{index} exceeded 180 seconds')
                content = log.read_text(errors='replace') if log.exists() else ''
                for key, marker in [('title', 'TITLE READY'), ('room', 'ROOM READY'),
                                    ('begin', 'MEASURE BEGIN'), ('end', 'MEASURE END')]:
                    if key not in markers and f'SIGNAL BENCH {marker}' in content:
                        markers[key] = elapsed
                if 'begin' in markers and 'end' not in markers:
                    sample = memory(player.pid)
                    if sample:
                        samples.append(dict(seconds=elapsed, **sample))
                time.sleep(.2)
            if player.returncode != 0 or not report.exists() or len(markers) != 4:
                raise RuntimeError(f'{label}-{index} failed; see {log}')
        finally:
            if player.poll() is None:
                player.terminate()
                try:
                    player.wait(timeout=10)
                except subprocess.TimeoutExpired:
                    player.kill()
                    player.wait()
    result = dict(label=label, run=index, startup_wall_seconds=markers,
                  memory_mean_bytes={key: statistics.mean(s[key] for s in samples)
                                     for key in ('Rss', 'Pss', 'Private_Clean', 'Private_Dirty')},
                  peak_sampled_rss_bytes=max(s['Rss'] for s in samples), samples=samples)
    stem.with_suffix('.metrics.json').write_text(json.dumps(result, indent=2) + '\n')
    print(f'{label}-{index}: title {markers["title"]:.2f}s; room {markers["room"]:.2f}s; '
          f'RSS {result["memory_mean_bytes"]["Rss"] / 1048576:.1f} MiB', flush=True)
    return result


def aggregate(directory, metrics):
    result = {}
    for label in ('baseline', 'candidate'):
        runs = [r for r in metrics if r['label'] == label]
        frames = []
        fps = []
        for r in runs:
            with (directory / f'{label}-{r["run"]}.csv').open() as stream:
                values = [float(row['ms']) for row in csv.DictReader(stream)]
            frames.extend(values)
            fps.append(1000 * len(values) / sum(values))
        frames.sort()
        tail = frames[-math.ceil(len(frames) * .005):]
        result[label] = dict(average_fps=1000 * len(frames) / sum(frames), per_run_fps=fps,
                            p99_5_ms=frames[math.ceil(len(frames)*.995)-1],
                            low_0_5_fps=1000 * len(tail) / sum(tail),
                            median_title_seconds=statistics.median(r['startup_wall_seconds']['title'] for r in runs),
                            median_room_seconds=statistics.median(r['startup_wall_seconds']['room'] for r in runs),
                            mean_rss_bytes=statistics.mean(r['memory_mean_bytes']['Rss'] for r in runs),
                            mean_pss_bytes=statistics.mean(r['memory_mean_bytes']['Pss'] for r in runs))
    result['fps_gain_percent'] = (result['candidate']['average_fps'] / result['baseline']['average_fps'] - 1) * 100
    (directory / 'aggregate.json').write_text(json.dumps(result, indent=2) + '\n')
    print(json.dumps(result, indent=2), flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--baseline', type=Path, required=True)
    parser.add_argument('--candidate', type=Path, required=True)
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=True)
    if list(output.glob('*.metrics.json')):
        raise SystemExit('Choose a fresh output directory to avoid mixing runs')
    executables = dict(baseline=args.baseline.resolve(), candidate=args.candidate.resolve())
    metrics, counts = [], dict(baseline=0, candidate=0)
    # Reverse the middle pair to reduce systematic ordering effects.
    for label in ('baseline', 'candidate', 'candidate', 'baseline', 'baseline', 'candidate'):
        counts[label] += 1
        print(f'Start {label}-{counts[label]}', flush=True)
        metrics.append(run(executables[label], output, label, counts[label]))
    aggregate(output, metrics)


if __name__ == '__main__':
    main()
