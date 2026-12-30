#!/usr/bin/env python3
"""Writes what the Murmurs say, from taunts.txt, into the table that the game reads."""
from pathlib import Path

HERE = Path(__file__).parent
OUT = HERE.parent.parent / 'unity/Assets/LongNight/Game/Session/Scene/TauntLines.cs'
rows = [[p.strip() for p in line.split('|', 1)] for line in (HERE / 'taunts.txt').read_text(encoding='utf-8').splitlines() if line.strip() and not line.startswith('#')]
lines = ''.join(f'            ("{name}", "{words}"),\n' for name, words in rows)
OUT.write_text(f'''#nullable enable
namespace LongNight.Session
{{
    /// <summary>Written by tools/unity/taunts.py from tools/unity/taunts.txt. Do not edit it here.</summary>
    internal static class TauntLines
    {{
        internal static readonly (string Name, string Words)[] All =
        {{
{lines}        }};
    }}
}}
''', encoding='utf-8', newline='\n')
print(len(rows), 'lines')
