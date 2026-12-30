#nullable enable
using System.Collections.Generic;
using LongNight.World.Data;
using Unity.Collections;
using UnityEngine;

namespace LongNight.World
{
    /// <summary>Stands trees and rocks around the player, taken from pools. A tree outside the picture still throws its shadow into it.</summary>
    public sealed class TreeStreamer
    {
        private const float Cell = 32, Reach = 84, Forget = 112;

        private sealed class Standing { public GameObject Object = null!; public int Pool; }

        private readonly WorldLibrary _library;
        private readonly Transform _parent;
        private readonly NativeArray<StandingTree> _trees;
        /// <summary>Numbers of trees by cell, for the tiles that have been near.</summary>
        private readonly Dictionary<Vector2Int, List<int>> _cells = new Dictionary<Vector2Int, List<int>>();
        private readonly HashSet<int> _sorted = new HashSet<int>();
        private readonly Dictionary<Vector2Int, List<Standing>> _shown = new Dictionary<Vector2Int, List<Standing>>();
        private readonly Stack<List<Standing>> _lists = new Stack<List<Standing>>();
        private readonly List<Vector2Int> _drop = new List<Vector2Int>();
        private readonly Stack<Standing>[] _pools;
        private readonly int[] _firstPool;

        public TreeStreamer(WorldLibrary library, Transform parent)
        {
            _library = library; _parent = parent;
            _trees = library.trees.GetData<StandingTree>();
            _firstPool = new int[library.treeKinds.Length];
            int pools = 0;
            for (int i = 0; i < _firstPool.Length; i++) { _firstPool[i] = pools; pools += library.treeKinds[i].tints.Length; }
            _pools = new Stack<Standing>[pools];
            for (int i = 0; i < pools; i++) _pools[i] = new Stack<Standing>();
        }

        /// <summary>Fills cells, nearest first, until about <paramref name="budget"/> trees are placed. Returns true when none is missing.</summary>
        public bool Update(Vector3 focus, int budget)
        {
            _drop.Clear();
            foreach (KeyValuePair<Vector2Int, List<Standing>> c in _shown) if (Distance(c.Key, focus) > Forget) _drop.Add(c.Key);
            foreach (Vector2Int key in _drop) Clear(key);

            int reach = Mathf.CeilToInt(Reach / Cell) + 1;
            var middle = new Vector2Int(Mathf.FloorToInt(focus.x / Cell), Mathf.FloorToInt(focus.z / Cell));
            for (int ring = 0; ring <= reach; ring++)
            {
                for (int i = -ring; i <= ring; i++)
                {
                    for (int j = -ring; j <= ring; j++)
                    {
                        if (Mathf.Max(Mathf.Abs(i), Mathf.Abs(j)) != ring) continue;
                        var key = new Vector2Int(middle.x + i, middle.y + j);
                        if (_shown.ContainsKey(key) || Distance(key, focus) > Reach) continue;
                        if (budget <= 0) return false;
                        budget -= 1 + Fill(key);
                    }
                }
            }
            return true;
        }

        private static float Distance(Vector2Int key, Vector3 focus)
        {
            float x = (key.x + 0.5f) * Cell - focus.x, z = (key.y + 0.5f) * Cell - focus.z;
            return Mathf.Sqrt(x * x + z * z) - Cell * 0.71f;
        }

        private int Fill(Vector2Int key)
        {
            float x = (key.x + 0.5f) * Cell, z = (key.y + 0.5f) * Cell;
            if (_library.grid.Contains(x, z)) Sort(_library.grid.Index(_library.grid.Column(x), _library.grid.Row(z)));
            List<Standing> standing = _lists.Count > 0 ? _lists.Pop() : new List<Standing>();
            _shown[key] = standing;
            if (!_cells.TryGetValue(key, out List<int>? numbers)) return 0;
            foreach (int number in numbers)
            {
                StandingTree t = _trees[number];
                GameObject[] tints = _library.treeKinds[t.mesh].tints;
                int tint = Mathf.Min(t.tint, tints.Length - 1), pool = _firstPool[t.mesh] + tint;
                Standing s;
                if (_pools[pool].Count > 0) { s = _pools[pool].Pop(); s.Object.SetActive(true); }
                else
                {
                    s = new Standing { Object = Object.Instantiate(tints[tint], _parent), Pool = pool };
                    s.Object.hideFlags = HideFlags.DontSave;
                }
                Transform at = s.Object.transform;
                at.SetPositionAndRotation(new Vector3(t.x, t.y, t.z), Quaternion.Euler(0, t.yaw, 0));
                at.localScale = new Vector3(t.scale, t.scaleY, t.scale);
                standing.Add(s);
            }
            return numbers.Count;
        }

        private void Clear(Vector2Int key)
        {
            List<Standing> standing = _shown[key];
            foreach (Standing s in standing) { s.Object.SetActive(false); _pools[s.Pool].Push(s); }
            standing.Clear();
            _lists.Push(standing);
            _shown.Remove(key);
        }

        private void Sort(int tile)
        {
            if (!_sorted.Add(tile)) return;
            TreeRange range = _library.treeRanges[tile];
            for (int i = range.first; i < range.first + range.count; i++)
            {
                StandingTree t = _trees[i];
                var key = new Vector2Int(Mathf.FloorToInt(t.x / Cell), Mathf.FloorToInt(t.z / Cell));
                if (!_cells.TryGetValue(key, out List<int>? list)) _cells[key] = list = new List<int>();
                list.Add(i);
            }
        }
    }
}
