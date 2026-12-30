"""
Plays people, their weapons and the beasts through everything they do, and measures how deep anything lies in anything else.
    python unity/Tools/ClipAudit/People/audit.py [--quick] [--only TEXT[,TEXT]] [--work FOLDER] [--pictures N] [--procs N]
Ends with exit code 1 when something is deeper than LIMITS allows. Needs dotnet 8 or newer, and `pip install bpy numpy numba pillow`.
"""
import argparse, json, os, subprocess, sys, time
from collections import defaultdict
from pathlib import Path
HERE = Path(__file__).resolve().parent; ROOT = HERE.parents[3]; sys.path.insert(0, str(HERE))

# Deepest allowed in metres for a body of 1.8 m (beasts by their size), and the share of all frames that may pass 2 cm.
LIMITS = json.loads((HERE / 'limits.json').read_text())
CALLINGS = ['soldier', 'merchant', 'farmer', 'cook', 'professor']; WEAPONS = ['sword', 'knife', 'axe', 'spear', 'crossbow']; FOLK = ['townsman', 'townswoman', 'guard', 'hunter']; PROPS = ['-', 'broom', 'shovel', 'pole', 'halberd', 'buckets', 'basket', 'crate', 'barrel', 'bread', 'mug', 'book', 'flowers', 'handcart', 'hoop']; BEASTS = ['warden', 'voice', 'marrow', 'saint', 'hound']


def jobs(quick):
    """(run, one body test every so many frames). Weapons and lanterns are tested in every frame."""
    out = []
    for i, k in enumerate(CALLINGS):
        for j, w in enumerate(WEAPONS):
            if quick and (i + j) % 4: continue
            own = (i + j) % 2; out += [(f'{k}:{w}:0:fight:{1 + j}', 4 if j == i or w == 'spear' else 12), (f'{k}:{w}:{own}:cuts:{2 + j}', 12), (f'{k}:{w}:{1 - own}:travel:{3 + j}', 12)]
            if not quick: out.append((f'{k}:{w}:1:fight:{4 + j}', 24))
        out += [(f'{k}:-:1:life:{i}', 6), (f'{k}:-:0:travel:{i}', 6)]
        if not quick: out += [(f'{k}:{WEAPONS[i]}:0:{t}:1', 12) for t in ('uphill', 'downhill', 'steps')]
    for i, k in enumerate(FOLK): out += [(f'{k}:-:0:life:{i}', 6), (f'{k}:-:1:travel:{i + 1}', 6)]
    for i, p in enumerate(PROPS): out.append((f"{['townsman', 'townswoman', 'guard', 'hunter'][i % 3] if p != 'halberd' else 'guard'}:{p}:0:work:{i}", 6))
    for k in BEASTS: out.append((f'{k}:-:0:beast:1', 6))
    if not quick: out += [('warden:-:0:uphill:1', 12), ('hound:-:0:steps:1', 12), ('townswoman:-:0:uphill:1', 12), ('townswoman:-:1:steps:1', 12)]
    return out


def one(task):
    """Measures one run and writes every finding down."""
    import numpy as np, measure as M, show
    work, job, body = task; name = job.replace(':', '_'); kind, w, lamp, programme, seed = job.split(':'); t = time.time(); rows = []
    fig = show.figure(work, kind); run = M.read(Path(work) / 'run' / f'{name}.bin'); holds = w if w != '-' else 'crook' if kind == 'saint' else None; weapon = show.gear(work, holds, fig if programme != 'work' or w in ('broom', 'shovel', 'pole', 'halberd') else None) if holds and (Path(work) / f'mesh/gear_{show.mesh_of(holds)}.npz').exists() else None; found_names = []
    for f, found in M.frames(fig, run, weapon, show.gear(work, 'lantern') if lamp == '1' else None, programme, 1, body):
        for k, v in found.items():
            if k not in found_names: found_names.append(k)
            rows.append((f, found_names.index(k), *v))
    np.savez_compressed(Path(work) / 'found' / f'{name}.npz', rows=np.array(rows, float).reshape(-1, 7), names=np.array(found_names), frames=len(run['scene']), body=body, size=fig.size, scene=run['scene'], scenes=np.array(run['names'])); return f'{job} {len(run["scene"])} frames, {time.time() - t:.0f} s'


def summary(work, wanted):
    """Every finding of every run, with its deepest moment and how often it is deeper than 2 cm."""
    import numpy as np
    table = []
    for job, _ in wanted:
        d = np.load(Path(work) / 'found' / (job.replace(':', '_') + '.npz')); rows, size = d['rows'], float(d['size']); scene, scenes = d['scene'], d['scenes']
        for i, n in enumerate(d['names']):
            r = rows[rows[:, 1] == i]; n = str(n); each = 1 if n.startswith(('weapon', 'load', 'lantern', 'feet', 'hem', 'body', 'hat')) else int(d['body']); total = int(d['frames']) / each; scale = 1 if n == 'cloth stretched' else size; deep = 1.6 if n == 'cloth stretched' else 0.02 * size; worst = {}
            for q in r[np.argsort(-r[:, 2])]:
                s = str(scenes[scene[int(q[0])]])
                if s not in worst: worst[s] = (int(q[0]), q[2] / scale, q[3])
                if len(worst) >= 6: break
            table.append(dict(job=job, kind=job.split(':')[0], weapon=job.split(':')[1], finding=n, depth=float(r[:, 2].max() / scale), metres=float(r[:, 2].max()), share=float((r[:, 2] > deep).sum() / total), area=float(r[:, 3].max()), moments=[dict(scene=s, frame=f, depth=float(a), area=float(b)) for s, (f, a, b) in worst.items()]))
    return table


def main():
    p = argparse.ArgumentParser(); p.add_argument('--quick', action='store_true'); p.add_argument('--only', default=''); p.add_argument('--work', default=os.environ.get('CLIP_WORK', str(ROOT / 'node_modules/.clip-people'))); p.add_argument('--pictures', type=int, default=20); p.add_argument('--procs', type=int, default=2); p.add_argument('--art', default=str(ROOT / 'unity/Assets/LongNight')); a = p.parse_args()
    os.environ.setdefault('NUMBA_NUM_THREADS', '1'); work = Path(a.work); [(work / d).mkdir(parents=True, exist_ok=True) for d in ('run', 'found', 'pictures')]; wanted = [j for j in jobs(a.quick) if not a.only or any(all(q in j[0].split(':') for q in t.split('+')) for t in a.only.split(','))]
    subprocess.run([sys.executable, HERE / 'extract.py', work], env={**os.environ, 'CLIP_ART': a.art}, check=True, stdout=subprocess.DEVNULL)
    env = {**os.environ, 'DOTNET_CLI_TELEMETRY_OPTOUT': '1'}; b = subprocess.run(['dotnet', 'build', '-c', 'Release', HERE / 'Perform', f'-p:Art={a.art}', '-o', work / 'bin', f'-p:BaseIntermediateOutputPath={work}/obj/'], env=env, capture_output=True, text=True)
    if b.returncode: sys.exit('\n'.join(l for l in b.stdout.splitlines() if 'error' in l))
    [f.unlink() for f in (work / 'run').glob('*.bin')]; played = subprocess.run(['dotnet', work / 'bin/Perform.dll', work / 'run', a.art, *[j for j, _ in wanted]], env=env, check=True, capture_output=True, text=True).stdout; print(*[l for l in played.splitlines() if 'cannot' in l], sep='\n')
    wanted = [j for j in wanted if (work / 'run' / f"{j[0].replace(':', '_')}.bin").exists()]
    from concurrent.futures import ProcessPoolExecutor; import multiprocessing as mp; t = time.time()
    with ProcessPoolExecutor(a.procs, mp_context=mp.get_context('spawn')) as pool:
        from concurrent.futures import as_completed; tasks = [pool.submit(one, (str(work), j, e)) for j, e in sorted(wanted)]; [print(t.result(), flush=True) for t in as_completed(tasks)]
    table = summary(work, wanted); (work / 'summary.json').write_text(json.dumps(table, indent=1)); sys.exit(report(work, table, a.pictures))


def report(work, table, pictures):
    best = defaultdict(lambda: None); shares = defaultdict(list)
    for r in table:
        k = (r['finding'], r['kind']); shares[k].append(r['share'])
        if best[k] is None or r['depth'] > best[k]['depth']: best[k] = r
    groups = defaultdict(list); bad = []
    for (f, k), r in best.items(): groups[f].append((k, r, max(shares[(f, k)])))
    for f in sorted(groups, key=lambda f: -max(r['depth'] for _, r, _ in groups[f])):
        limit = next((v for q, v in LIMITS.items() if isinstance(v, list) and (f == q or f.rsplit(' ', 1)[0] == q or q.endswith('*') and f.startswith(q[:-1]))), None)
        print(f'\n{f}' + (f'   (limit {limit[0]:g}, share {limit[1]:.1%})' if limit else ''))
        for k, r, s in sorted(groups[f], key=lambda x: -x[1]['depth']):
            over = limit and f not in LIMITS['by design'].get(k, ()) and (r['depth'] > limit[0] or s > limit[1]); m = r['moments'][0]; unit = f"{r['depth']:.2f} times" if f == 'cloth stretched' else f"{r['depth'] * 100:5.1f} cm"; print(f"  {'!' if over else ' '} {k:11s} {unit}  {s:6.1%} of frames  {r['job']} frame {m['frame']}, {m['scene']}")
            if over: bad.append((f, k, r))
    if pictures:
        import numpy as np; from PIL import Image; import show; rows = []
        for f, k, r in sorted(bad, key=lambda x: -x[2]['depth'])[:pictures]: rows.append(np.asarray(show.tile(work, r['job'].replace(':', '_'), r['moments'][0]['frame'], f)[0]))
        for i in range(0, len(rows), 6): Image.fromarray(np.concatenate(rows[i:i + 6])).save(work / 'pictures' / f'worst_{i // 6}.jpg', quality=85)
    print(f'\n{len(bad)} findings above the limits.' if bad else '\nEverything within the limits.'); return 1 if bad else 0


if __name__ == '__main__': main()
