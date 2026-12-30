"""Writes the list for whoever makes the sounds, from cues.txt and music.txt. The game reads the same two files."""
import pathlib, sys

here = pathlib.Path(__file__).parent


def rows(name):
    for line in (here / name).read_text(encoding='utf-8').splitlines():
        if line.strip() and not line.startswith('#'):
            yield [part.strip() for part in line.split('|')]


out = ['# Sounds to make', '',
       'Files go to `unity/Assets/LongNight/Art/Sound` as `<cue>_<n>.ogg` or `.wav`, with n from 1. Mono for everything',
       'except beds (`amb_*`) and music, which are stereo. 48 kHz. Trim silence at the start to under 5 ms, peak at -3 dBFS.',
       'No room or reverb in a sound unless its line asks for one: the game adds the place. Loops must be seamless.',
       'Every take must be a different performance of the same thing. All original: imitate no existing game or film.', '',
       '| Cue | Seconds | Takes | Loop | Description |', '|---|---|---|---|---|']
cues = list(rows('cues.txt'))
out += ['| ' + ' | '.join(r) + ' |' for r in cues]
out += ['', '# Music', '',
        '4/4, exact tempo, first beat at the very first sample, loops cut exactly on the bar. Instruments only, no lyrics.', '',
        '| Piece | Files | Tempo | Key | Bars | Loop | Description |', '|---|---|---|---|---|---|---|']
out += ['| ' + ' | '.join(r) + ' |' for r in rows('music.txt')]
pathlib.Path(sys.argv[1]).write_text('\n'.join(out) + '\n', encoding='utf-8')
print(len(cues), 'cues,', sum(int(r[2]) for r in cues), 'files')
