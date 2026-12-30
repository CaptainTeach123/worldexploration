#!/usr/bin/env python3
"""Measures the older recorded lines in Art/Sound/Voice and adds them to sounds.json, so that they are as loud as the
newer ones. Needs ffmpeg. Run it again after adding a line: python3 tools/unity/measure-voice.py"""
import json, os, re, subprocess, sys
HERE = os.path.join(os.path.dirname(__file__), '../../unity/Assets/LongNight/Art/Sound')
WANTED = -22.5  # LUFS, the middle of the measured lines
path = os.path.join(HERE, 'sounds.json')
data = json.load(open(path))
data['files'] = [f for f in data['files'] if not f['file'].startswith('Voice/')]
room = -data['mixer']['group_gain_db']['speech'] - 1.5  # the most that a peak at 0 dB may be raised
for name in sorted(os.listdir(os.path.join(HERE, 'Voice'))):
    if not name.endswith(('.mp3', '.ogg', '.wav')): continue
    out = subprocess.run(['ffmpeg', '-hide_banner', '-i', os.path.join(HERE, 'Voice', name), '-af', 'ebur128=peak=true', '-f', 'null', '-'], capture_output=True, text=True).stderr
    lufs, peak = float(re.findall(r'I:\s+(-?[\d.]+) LUFS', out)[-1]), float(re.findall(r'Peak:\s+(-?[\d.]+) dBFS', out)[-1])
    h, m, s = re.search(r'Duration: (\d+):(\d+):([\d.]+)', out).groups()
    trim = max(-8, min(WANTED - lufs, room - peak, 6))
    data['files'].append({'cue': re.sub(r'\.\w+$', '', name), 'take': 1, 'file': 'Voice/' + name, 'seconds': round(int(h) * 3600 + int(m) * 60 + float(s), 3), 'channels': 1, 'loop': False,
                          'lufs': lufs, 'true_peak_dbtp': peak, 'group': 'speech', 'trim_db': round(trim, 1)})
json.dump(data, open(path, 'w'), indent=1)
print(sum(f['file'].startswith('Voice/') for f in data['files']), 'lines')
