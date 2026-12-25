using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.Json;

namespace Lab8
{
    internal static class Program
    {
        private const int NodeCount = 35;
        private const int MinRange = -15;
        private const int MaxRange = 78;
        private const int TargetX = 45;
        private const int BPlusOrder = 12;

        private sealed class TreeNode
        {
            public int Value;
            public TreeNode? Left;
            public TreeNode? Right;
            public TreeNode? Parent;

            public TreeNode(int value, TreeNode? parent = null)
            {
                Value = value;
                Parent = parent;
            }
        }

        private sealed class BPlusNode
        {
            public bool IsLeaf;
            public List<int> Keys = new List<int>();
            public List<BPlusNode> Children = new List<BPlusNode>();
            public BPlusNode? NextLeaf;
        }

        private sealed class BPlusTree
        {
            public int Order { get; }
            public BPlusNode Root { get; private set; }

            public BPlusTree(int order)
            {
                Order = Math.Max(3, order);
                Root = new BPlusNode { IsLeaf = true };
            }

            public void Insert(int key)
            {
                int maxKeys = Order - 1;
                if (Root.Keys.Count >= maxKeys)
                {
                    BPlusNode newRoot = new BPlusNode { IsLeaf = false };
                    newRoot.Children.Add(Root);
                    SplitChild(newRoot, 0);
                    Root = newRoot;
                }
                InsertNonFull(Root, key);
            }

            private void InsertNonFull(BPlusNode node, int key)
            {
                int maxKeys = Order - 1;
                if (node.IsLeaf)
                {
                    int idx = node.Keys.BinarySearch(key);
                    if (idx < 0) idx = ~idx;
                    node.Keys.Insert(idx, key);
                    return;
                }

                int childIdx = 0;
                while (childIdx < node.Keys.Count && key >= node.Keys[childIdx])
                {
                    childIdx++;
                }

                BPlusNode child = node.Children[childIdx];
                if (child.Keys.Count >= maxKeys)
                {
                    SplitChild(node, childIdx);
                    if (key >= node.Keys[childIdx])
                    {
                        childIdx++;
                    }
                }

                InsertNonFull(node.Children[childIdx], key);
            }

            private void SplitChild(BPlusNode parent, int index)
            {
                BPlusNode full = parent.Children[index];
                int mid = full.Keys.Count / 2;
                BPlusNode right = new BPlusNode { IsLeaf = full.IsLeaf };

                if (full.IsLeaf)
                {
                    right.Keys.AddRange(full.Keys.GetRange(mid, full.Keys.Count - mid));
                    full.Keys.RemoveRange(mid, full.Keys.Count - mid);
                    right.NextLeaf = full.NextLeaf;
                    full.NextLeaf = right;

                    parent.Keys.Insert(index, right.Keys[0]);
                    parent.Children.Insert(index + 1, right);
                }
                else
                {
                    int promotedKey = full.Keys[mid];
                    right.Keys.AddRange(full.Keys.GetRange(mid + 1, full.Keys.Count - mid - 1));
                    full.Keys.RemoveRange(mid, full.Keys.Count - mid);

                    right.Children.AddRange(full.Children.GetRange(mid + 1, full.Children.Count - mid - 1));
                    full.Children.RemoveRange(mid + 1, full.Children.Count - mid - 1);

                    parent.Keys.Insert(index, promotedKey);
                    parent.Children.Insert(index + 1, right);
                }
            }

            public List<int> CollectLeafKeys()
            {
                BPlusNode cur = Root;
                while (!cur.IsLeaf && cur.Children.Count > 0)
                {
                    cur = cur.Children[0];
                }

                List<int> result = new List<int>();
                while (cur != null)
                {
                    result.AddRange(cur.Keys);
                    cur = cur.NextLeaf!;
                }
                return result;
            }
        }

        private enum RbColor { Red, Black }

        private sealed class RbNode
        {
            public int Value;
            public RbColor Color;
            public RbNode? Left;
            public RbNode? Right;
            public RbNode? Parent;

            public RbNode(int value, RbColor color)
            {
                Value = value;
                Color = color;
            }
        }

        private sealed class RedBlackTree
        {
            public RbNode? Root { get; private set; }

            public static RedBlackTree FromBPlus(BPlusTree bPlus)
            {
                RedBlackTree rb = new RedBlackTree();
                List<int> uniqueSorted = bPlus.CollectLeafKeys().Distinct().OrderBy(x => x).ToList();
                foreach (int key in uniqueSorted)
                {
                    rb.Insert(key);
                }
                return rb;
            }

            public void Insert(int key)
            {
                RbNode node = new RbNode(key, RbColor.Red);
                if (Root == null)
                {
                    Root = node;
                    node.Color = RbColor.Black;
                    return;
                }

                RbNode? cur = Root;
                RbNode? parent = null;
                while (cur != null)
                {
                    parent = cur;
                    if (key < cur.Value) cur = cur.Left;
                    else if (key > cur.Value) cur = cur.Right;
                    else return;
                }

                node.Parent = parent;
                if (key < parent!.Value) parent.Left = node;
                else parent.Right = node;

                FixInsert(node);
            }

            private void FixInsert(RbNode node)
            {
                while (node.Parent != null && node.Parent.Color == RbColor.Red)
                {
                    RbNode parent = node.Parent;
                    RbNode? grand = parent.Parent;
                    if (grand == null) break;

                    if (parent == grand.Left)
                    {
                        RbNode? uncle = grand.Right;
                        if (uncle != null && uncle.Color == RbColor.Red)
                        {
                            parent.Color = RbColor.Black;
                            uncle.Color = RbColor.Black;
                            grand.Color = RbColor.Red;
                            node = grand;
                        }
                        else
                        {
                            if (node == parent.Right)
                            {
                                node = parent;
                                RotateLeft(node);
                                parent = node.Parent!;
                            }
                            parent.Color = RbColor.Black;
                            grand.Color = RbColor.Red;
                            RotateRight(grand);
                        }
                    }
                    else
                    {
                        RbNode? uncle = grand.Left;
                        if (uncle != null && uncle.Color == RbColor.Red)
                        {
                            parent.Color = RbColor.Black;
                            uncle.Color = RbColor.Black;
                            grand.Color = RbColor.Red;
                            node = grand;
                        }
                        else
                        {
                            if (node == parent.Left)
                            {
                                node = parent;
                                RotateRight(node);
                                parent = node.Parent!;
                            }
                            parent.Color = RbColor.Black;
                            grand.Color = RbColor.Red;
                            RotateLeft(grand);
                        }
                    }
                }

                if (Root != null) Root.Color = RbColor.Black;
            }

            private void RotateLeft(RbNode x)
            {
                RbNode y = x.Right!;
                x.Right = y.Left;
                if (y.Left != null) y.Left.Parent = x;
                y.Parent = x.Parent;

                if (x.Parent == null) Root = y;
                else if (x == x.Parent.Left) x.Parent.Left = y;
                else x.Parent.Right = y;

                y.Left = x;
                x.Parent = y;
            }

            private void RotateRight(RbNode y)
            {
                RbNode x = y.Left!;
                y.Left = x.Right;
                if (x.Right != null) x.Right.Parent = y;
                x.Parent = y.Parent;

                if (y.Parent == null) Root = x;
                else if (y == y.Parent.Right) y.Parent.Right = x;
                else y.Parent.Left = x;

                x.Right = y;
                y.Parent = x;
            }

            public string ValidateInvariants()
            {
                if (Root == null) return "empty (valid)";
                if (Root.Color != RbColor.Black) return "FAIL: root is not black";

                bool noRedRed = true;
                int expectedBlackHeight = -1;
                bool blackHeightOk = true;

                void Dfs(RbNode? node, RbColor parentColor, int blackCount)
                {
                    if (node == null)
                    {
                        if (expectedBlackHeight == -1) expectedBlackHeight = blackCount;
                        else if (expectedBlackHeight != blackCount) blackHeightOk = false;
                        return;
                    }

                    if (node.Color == RbColor.Red && parentColor == RbColor.Red)
                        noRedRed = false;

                    int nextBlack = blackCount + (node.Color == RbColor.Black ? 1 : 0);
                    Dfs(node.Left, node.Color, nextBlack);
                    Dfs(node.Right, node.Color, nextBlack);
                }

                Dfs(Root, RbColor.Black, 0);
                return noRedRed && blackHeightOk
                    ? $"OK (blackHeight={expectedBlackHeight}, noRedRed=true)"
                    : $"FAIL (noRedRed={noRedRed}, blackHeightOk={blackHeightOk})";
            }
        }

        private sealed class AnalysisResult
        {
            public int Seed { get; set; }
            public List<int> RawValues { get; set; } = new List<int>();
            public long Sum { get; set; }
            public string ProductMult3 { get; set; } = "none";
            public double Average { get; set; }
            public int CountX { get; set; }
            public int MaxValue { get; set; }
            public int MaxCount { get; set; }
            public bool HasDuplicates { get; set; }
            public int MaxFrequency { get; set; }
            public bool IsSymmetric { get; set; }
            public bool IsBst { get; set; }
            public string RbInvariants { get; set; } = "unknown";
            public List<int> BstLeavesSorted { get; set; } = new List<int>();
            public int NegCount { get; set; }
            public int PosCount { get; set; }
            public List<int> UnequalSubtreeCountNodes { get; set; } = new List<int>();
            public List<int> UnequalSubtreeHeightNodes { get; set; } = new List<int>();
            public List<List<int>> MinWeightRootToLeafPaths { get; set; } = new List<List<int>>();
            public int MinWeightSum { get; set; }
            public int LastPositiveLevel { get; set; } = -1;
            public List<string> LevelStats { get; set; } = new List<string>();
            public long OddLevelsSum { get; set; }
            public int MinLeafToLeafPath { get; set; }
            public int MaxLeafToLeafPath { get; set; }
            public int RemovedForStrictBinary { get; set; }
            public List<int> InOrder { get; set; } = new List<int>();
            public List<int> PreOrder { get; set; } = new List<int>();
            public List<int> PostOrder { get; set; } = new List<int>();
        }

        private sealed class DatasetBundle
        {
            public int Seed { get; set; }
            public AnalysisResult Analysis { get; set; } = new AnalysisResult();
            public Dictionary<string, string> Svgs { get; set; } = new Dictionary<string, string>();
        }

        private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
        {
            WriteIndented = false,
            PropertyNamingPolicy = null
        };

        private static void Main(string[] args)
        {
            string outDir = "site";
            int[] seeds = new[] { 25, 108, 2026, 777, 9001 };

            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--out" && i + 1 < args.Length)
                {
                    outDir = args[++i];
                }
                else if (args[i] == "--seeds" && i + 1 < args.Length)
                {
                    seeds = args[++i]
                        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .Select(s => int.Parse(s, CultureInfo.InvariantCulture))
                        .ToArray();
                }
            }

            Directory.CreateDirectory(outDir);
            List<DatasetBundle> bundles = new List<DatasetBundle>();

            foreach (int seed in seeds)
            {
                bundles.Add(BuildDataset(seed));
            }

            string jsonPath = Path.Combine(outDir, "data.json");
            string htmlPath = Path.Combine(outDir, "index.html");

            string jsonPayload = JsonSerializer.Serialize(bundles, JsonOpts);
            File.WriteAllText(jsonPath, jsonPayload, Encoding.UTF8);

            string html = BuildHtmlPage(bundles, jsonPayload);
            File.WriteAllText(htmlPath, html, Encoding.UTF8);

            Console.WriteLine($"Generated {bundles.Count} datasets -> {htmlPath}");
        }

        private static DatasetBundle BuildDataset(int seed)
        {
            Random rng = new Random(seed);
            List<int> values = new List<int>(NodeCount);
            for (int i = 0; i < NodeCount; i++)
            {
                values.Add(rng.Next(MinRange, MaxRange + 1));
            }

            TreeNode? bstRoot = null;
            BPlusTree bPlus = new BPlusTree(BPlusOrder);
            foreach (int v in values)
            {
                bstRoot = InsertBst(bstRoot, v);
                bPlus.Insert(v);
            }

            int[] neg = values.Where(x => x < 0).OrderBy(x => x).ToArray();
            int[] nonNeg = values.Where(x => x >= 0).OrderBy(x => x).ToArray();
            TreeNode? negBalanced = BuildBalancedFromSorted(neg, 0, neg.Length - 1);
            TreeNode? posBalanced = BuildBalancedFromSorted(nonNeg, 0, nonNeg.Length - 1);

            int removed = 0;
            TreeNode? strictRoot = PruneToStrictBinary(CloneTree(bstRoot), ref removed);

            RedBlackTree rbTree = RedBlackTree.FromBPlus(bPlus);
            AnalysisResult analysis = Analyze(seed, bstRoot, values, neg.Length, nonNeg.Length, removed, rbTree);

            Dictionary<string, string> svgs = new Dictionary<string, string>
            {
                ["bst"] = RenderBinarySvg(bstRoot, _ => "#2d6cdf"),
                ["neg"] = RenderBinarySvg(negBalanced, _ => "#1f7a8c"),
                ["pos"] = RenderBinarySvg(posBalanced, _ => "#2b6cb0"),
                ["strict"] = RenderBinarySvg(strictRoot, _ => "#5a67d8"),
                ["bplus"] = RenderBPlusSvg(bPlus.Root),
                ["rb"] = RenderRbSvg(rbTree.Root)
            };

            return new DatasetBundle
            {
                Seed = analysis.Seed,
                Analysis = analysis,
                Svgs = svgs
            };
        }

        private static TreeNode? InsertBst(TreeNode? root, int value, TreeNode? parent = null)
        {
            if (root == null) return new TreeNode(value, parent);
            if (value <= root.Value) root.Left = InsertBst(root.Left, value, root);
            else root.Right = InsertBst(root.Right, value, root);
            return root;
        }

        private static TreeNode? BuildBalancedFromSorted(int[] arr, int left, int right, TreeNode? parent = null)
        {
            if (left > right) return null;
            int mid = left + (right - left) / 2;
            TreeNode node = new TreeNode(arr[mid], parent);
            node.Left = BuildBalancedFromSorted(arr, left, mid - 1, node);
            node.Right = BuildBalancedFromSorted(arr, mid + 1, right, node);
            return node;
        }

        private static TreeNode? CloneTree(TreeNode? node, TreeNode? parent = null)
        {
            if (node == null) return null;
            TreeNode copy = new TreeNode(node.Value, parent);
            copy.Left = CloneTree(node.Left, copy);
            copy.Right = CloneTree(node.Right, copy);
            return copy;
        }

        private static int CountNodes(TreeNode? node) =>
            node == null ? 0 : 1 + CountNodes(node.Left) + CountNodes(node.Right);

        private static int Height(TreeNode? node) =>
            node == null ? 0 : 1 + Math.Max(Height(node.Left), Height(node.Right));

        private static bool IsMirror(TreeNode? a, TreeNode? b)
        {
            if (a == null && b == null) return true;
            if (a == null || b == null) return false;
            return IsMirror(a.Left, b.Right) && IsMirror(a.Right, b.Left);
        }

        private static bool IsBstValid(TreeNode? node, long min, long max)
        {
            if (node == null) return true;
            if (node.Value < min || node.Value > max) return false;
            return IsBstValid(node.Left, min, node.Value) && IsBstValid(node.Right, node.Value, max);
        }

        private static void CollectLeaves(TreeNode? node, List<int> leaves)
        {
            if (node == null) return;
            if (node.Left == null && node.Right == null)
            {
                leaves.Add(node.Value);
                return;
            }
            CollectLeaves(node.Left, leaves);
            CollectLeaves(node.Right, leaves);
        }

        private static void CollectMinWeightPaths(
            TreeNode? node,
            List<int> currentPath,
            int currentSum,
            ref int bestSum,
            List<List<int>> bestPaths)
        {
            if (node == null) return;
            currentPath.Add(node.Value);
            currentSum += node.Value;

            if (node.Left == null && node.Right == null)
            {
                if (currentSum < bestSum)
                {
                    bestSum = currentSum;
                    bestPaths.Clear();
                    bestPaths.Add(new List<int>(currentPath));
                }
                else if (currentSum == bestSum)
                {
                    bestPaths.Add(new List<int>(currentPath));
                }
            }
            else
            {
                CollectMinWeightPaths(node.Left, currentPath, currentSum, ref bestSum, bestPaths);
                CollectMinWeightPaths(node.Right, currentPath, currentSum, ref bestSum, bestPaths);
            }

            currentPath.RemoveAt(currentPath.Count - 1);
        }

        private static (int minPath, int maxPath) ComputeLeafToLeafDiameter(TreeNode? root)
        {
            List<TreeNode> leaves = new List<TreeNode>();
            CollectLeafNodes(root, leaves);
            if (leaves.Count < 2) return (0, 0);

            Dictionary<TreeNode, List<TreeNode>> adj = new Dictionary<TreeNode, List<TreeNode>>();
            BuildUndirectedGraph(root, adj);

            int minDist = int.MaxValue;
            int maxDist = 0;

            for (int i = 0; i < leaves.Count; i++)
            {
                Dictionary<TreeNode, int> dist = BfsDistances(leaves[i], adj);
                for (int j = i + 1; j < leaves.Count; j++)
                {
                    if (dist.TryGetValue(leaves[j], out int d))
                    {
                        if (d < minDist) minDist = d;
                        if (d > maxDist) maxDist = d;
                    }
                }
            }

            return (minDist == int.MaxValue ? 0 : minDist, maxDist);
        }

        private static void CollectLeafNodes(TreeNode? node, List<TreeNode> leaves)
        {
            if (node == null) return;
            if (node.Left == null && node.Right == null) leaves.Add(node);
            CollectLeafNodes(node.Left, leaves);
            CollectLeafNodes(node.Right, leaves);
        }

        private static void BuildUndirectedGraph(TreeNode? node, Dictionary<TreeNode, List<TreeNode>> adj)
        {
            if (node == null) return;
            if (!adj.ContainsKey(node)) adj[node] = new List<TreeNode>();
            if (node.Left != null)
            {
                adj[node].Add(node.Left);
                if (!adj.ContainsKey(node.Left)) adj[node.Left] = new List<TreeNode>();
                adj[node.Left].Add(node);
                BuildUndirectedGraph(node.Left, adj);
            }
            if (node.Right != null)
            {
                adj[node].Add(node.Right);
                if (!adj.ContainsKey(node.Right)) adj[node.Right] = new List<TreeNode>();
                adj[node.Right].Add(node);
                BuildUndirectedGraph(node.Right, adj);
            }
        }

        private static Dictionary<TreeNode, int> BfsDistances(TreeNode start, Dictionary<TreeNode, List<TreeNode>> adj)
        {
            Dictionary<TreeNode, int> dist = new Dictionary<TreeNode, int> { [start] = 0 };
            Queue<TreeNode> q = new Queue<TreeNode>();
            q.Enqueue(start);

            while (q.Count > 0)
            {
                TreeNode cur = q.Dequeue();
                foreach (TreeNode nxt in adj[cur])
                {
                    if (!dist.ContainsKey(nxt))
                    {
                        dist[nxt] = dist[cur] + 1;
                        q.Enqueue(nxt);
                    }
                }
            }
            return dist;
        }

        private static TreeNode? PruneToStrictBinary(TreeNode? node, ref int removedCount)
        {
            if (node == null) return null;
            node.Left = PruneToStrictBinary(node.Left, ref removedCount);
            node.Right = PruneToStrictBinary(node.Right, ref removedCount);

            if (node.Left != null && node.Right == null)
            {
                removedCount += CountNodes(node.Left);
                node.Left = null;
            }
            else if (node.Left == null && node.Right != null)
            {
                removedCount += CountNodes(node.Right);
                node.Right = null;
            }

            return node;
        }

        private static void Traversals(TreeNode? node, List<int> pre, List<int> inOrder, List<int> post)
        {
            if (node == null) return;
            pre.Add(node.Value);
            Traversals(node.Left, pre, inOrder, post);
            inOrder.Add(node.Value);
            Traversals(node.Right, pre, inOrder, post);
            post.Add(node.Value);
        }

        private static AnalysisResult Analyze(
            int seed,
            TreeNode? root,
            List<int> values,
            int negCount,
            int posCount,
            int removed,
            RedBlackTree rbTree)
        {
            AnalysisResult res = new AnalysisResult
            {
                Seed = seed,
                RawValues = new List<int>(values),
                NegCount = negCount,
                PosCount = posCount,
                RemovedForStrictBinary = removed,
                RbInvariants = rbTree.ValidateInvariants()
            };
            if (root == null || values.Count == 0) return res;

            res.Sum = values.Sum(x => (long)x);
            res.Average = (double)res.Sum / values.Count;
            res.CountX = values.Count(x => x == TargetX);
            res.MaxValue = values.Max();
            res.MaxCount = values.Count(x => x == res.MaxValue);

            BigInteger prod = BigInteger.One;
            bool hasMult3 = false;
            Dictionary<int, int> freq = new Dictionary<int, int>();

            foreach (int v in values)
            {
                freq[v] = freq.TryGetValue(v, out int c) ? c + 1 : 1;
                if (v % 3 == 0)
                {
                    prod *= new BigInteger(v);
                    hasMult3 = true;
                }
            }
            res.ProductMult3 = hasMult3 ? prod.ToString(CultureInfo.InvariantCulture) : "none";

            res.MaxFrequency = freq.Values.Max();
            res.HasDuplicates = res.MaxFrequency >= 2;
            res.IsSymmetric = IsMirror(root.Left, root.Right);
            res.IsBst = IsBstValid(root, long.MinValue, long.MaxValue);

            List<int> leaves = new List<int>();
            CollectLeaves(root, leaves);
            leaves.Sort();
            res.BstLeavesSorted = leaves;

            CollectImbalances(root, res);

            int bestSum = int.MaxValue;
            CollectMinWeightPaths(root, new List<int>(), 0, ref bestSum, res.MinWeightRootToLeafPaths);
            res.MinWeightSum = bestSum == int.MaxValue ? 0 : bestSum;

            Queue<(TreeNode node, int level)> q = new Queue<(TreeNode, int)>();
            q.Enqueue((root, 1));
            Dictionary<int, List<TreeNode>> levels = new Dictionary<int, List<TreeNode>>();

            while (q.Count > 0)
            {
                var (node, lvl) = q.Dequeue();
                if (!levels.TryGetValue(lvl, out var list))
                {
                    list = new List<TreeNode>();
                    levels[lvl] = list;
                }
                list.Add(node);
                if (node.Value > 0 && lvl > res.LastPositiveLevel) res.LastPositiveLevel = lvl;
                if (node.Left != null) q.Enqueue((node.Left, lvl + 1));
                if (node.Right != null) q.Enqueue((node.Right, lvl + 1));
            }

            foreach (var kv in levels.OrderBy(k => k.Key))
            {
                int lvl = kv.Key;
                var nodes = kv.Value;
                int maxLvl = nodes.Max(n => n.Value);
                int internalCnt = nodes.Count(n => n.Left != null || n.Right != null);
                int leafCnt = nodes.Count(n => n.Left == null && n.Right == null);
                long sumLvl = nodes.Sum(n => (long)n.Value);
                if (lvl % 2 == 1) res.OddLevelsSum += sumLvl;

                res.LevelStats.Add($"L{lvl}: max={maxLvl}, internal={internalCnt}, leaves={leafCnt}, sum={sumLvl}");
            }

            (res.MinLeafToLeafPath, res.MaxLeafToLeafPath) = ComputeLeafToLeafDiameter(root);
            Traversals(root, res.PreOrder, res.InOrder, res.PostOrder);
            return res;
        }

        private static void CollectImbalances(TreeNode? node, AnalysisResult res)
        {
            if (node == null) return;
            if (CountNodes(node.Left) != CountNodes(node.Right)) res.UnequalSubtreeCountNodes.Add(node.Value);
            if (Height(node.Left) != Height(node.Right)) res.UnequalSubtreeHeightNodes.Add(node.Value);
            CollectImbalances(node.Left, res);
            CollectImbalances(node.Right, res);
        }

        private sealed record LayoutNode<T>(T Ref, int Value, int X, int Y, LayoutNode<T>? Left, LayoutNode<T>? Right, string FillHex);

        private static string RenderBinarySvg(TreeNode? root, Func<TreeNode, string> colorSelector)
        {
            if (root == null)
                return "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"400\" height=\"120\"><text x=\"20\" y=\"60\" fill=\"#666\">Empty tree</text></svg>";

            const int stepX = 56;
            const int stepY = 76;
            const int pad = 42;
            const int r = 17;

            int nextSlot = 0;
            int maxDepth = 0;
            var all = new List<LayoutNode<TreeNode>>();

            LayoutNode<TreeNode>? Build(TreeNode? n, int depth)
            {
                if (n == null) return null;
                if (depth > maxDepth) maxDepth = depth;
                var left = Build(n.Left, depth + 1);
                int x = pad + nextSlot * stepX;
                int y = pad + depth * stepY;
                nextSlot++;
                var right = Build(n.Right, depth + 1);
                var ln = new LayoutNode<TreeNode>(n, n.Value, x, y, left, right, colorSelector(n));
                all.Add(ln);
                return ln;
            }

            Build(root, 0);
            return BuildTreeSvg(all, pad * 2 + Math.Max(1, nextSlot) * stepX, pad * 2 + (maxDepth + 1) * stepY, r);
        }

        private static string RenderRbSvg(RbNode? root)
        {
            if (root == null)
                return "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"400\" height=\"120\"><text x=\"20\" y=\"60\" fill=\"#666\">Empty RB tree</text></svg>";

            const int stepX = 56;
            const int stepY = 76;
            const int pad = 42;
            const int r = 17;

            int nextSlot = 0;
            int maxDepth = 0;
            var all = new List<LayoutNode<RbNode>>();

            LayoutNode<RbNode>? Build(RbNode? n, int depth)
            {
                if (n == null) return null;
                if (depth > maxDepth) maxDepth = depth;
                var left = Build(n.Left, depth + 1);
                int x = pad + nextSlot * stepX;
                int y = pad + depth * stepY;
                nextSlot++;
                var right = Build(n.Right, depth + 1);
                string fill = n.Color == RbColor.Red ? "#d73a4a" : "#24292f";
                var ln = new LayoutNode<RbNode>(n, n.Value, x, y, left, right, fill);
                all.Add(ln);
                return ln;
            }

            Build(root, 0);
            return BuildTreeSvg(all, pad * 2 + Math.Max(1, nextSlot) * stepX, pad * 2 + (maxDepth + 1) * stepY, r);
        }

        private static string BuildTreeSvg<T>(List<LayoutNode<T>> nodes, int w, int h, int r) where T : class
        {
            StringBuilder sb = new StringBuilder();
            sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{w}\" height=\"{h}\" viewBox=\"0 0 {w} {h}\">");

            foreach (var n in nodes)
            {
                if (n.Left != null)
                    sb.Append($"<line x1=\"{n.X}\" y1=\"{n.Y}\" x2=\"{n.Left.X}\" y2=\"{n.Left.Y}\" stroke=\"#64748b\" stroke-width=\"1.5\"/>");
                if (n.Right != null)
                    sb.Append($"<line x1=\"{n.X}\" y1=\"{n.Y}\" x2=\"{n.Right.X}\" y2=\"{n.Right.Y}\" stroke=\"#64748b\" stroke-width=\"1.5\"/>");
            }

            foreach (var n in nodes)
            {
                sb.Append($"<circle cx=\"{n.X}\" cy=\"{n.Y}\" r=\"{r}\" fill=\"{n.FillHex}\" stroke=\"#0f172a\" stroke-width=\"1.2\"/>");
                sb.Append($"<text x=\"{n.X}\" y=\"{n.Y + 4}\" text-anchor=\"middle\" fill=\"#fff\" font-family=\"Segoe UI,sans-serif\" font-size=\"11\" font-weight=\"700\">{n.Value}</text>");
            }

            sb.Append("</svg>");
            return sb.ToString();
        }

        private static string RenderBPlusSvg(BPlusNode root)
        {
            List<List<BPlusNode>> levels = new List<List<BPlusNode>>();
            Queue<(BPlusNode node, int depth)> q = new Queue<(BPlusNode, int)>();
            q.Enqueue((root, 0));

            while (q.Count > 0)
            {
                var (n, d) = q.Dequeue();
                if (levels.Count <= d) levels.Add(new List<BPlusNode>());
                levels[d].Add(n);
                foreach (BPlusNode ch in n.Children) q.Enqueue((ch, d + 1));
            }

            const int padX = 28;
            const int padY = 36;
            const int levelGapY = 118;
            const int boxGapX = 24;
            const int boxH = 38;

            var rects = new Dictionary<BPlusNode, (int x, int y, int w, int h)>();
            int maxRowRight = 0;

            for (int d = 0; d < levels.Count; d++)
            {
                var row = levels[d];
                int y = padY + d * levelGapY;
                int curX = padX;
                foreach (BPlusNode n in row)
                {
                    string text = n.Keys.Count == 0 ? "[empty]" : string.Join(" | ", n.Keys);
                    int boxW = Math.Max(84, text.Length * 8 + 24);
                    rects[n] = (curX, y, boxW, boxH);
                    curX += boxW + boxGapX;
                }
                if (curX > maxRowRight) maxRowRight = curX;
            }

            int w = Math.Max(400, maxRowRight + padX);
            int h = Math.Max(140, padY * 2 + levels.Count * levelGapY);

            StringBuilder sb = new StringBuilder();
            sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{w}\" height=\"{h}\" viewBox=\"0 0 {w} {h}\">");

            foreach (var row in levels)
            {
                foreach (BPlusNode parent in row)
                {
                    if (!rects.TryGetValue(parent, out var pr)) continue;
                    int px = pr.x + pr.w / 2;
                    int py = pr.y + pr.h;
                    foreach (BPlusNode child in parent.Children)
                    {
                        if (!rects.TryGetValue(child, out var cr)) continue;
                        sb.Append($"<line x1=\"{px}\" y1=\"{py}\" x2=\"{cr.x + cr.w / 2}\" y2=\"{cr.y}\" stroke=\"#788caa\" stroke-width=\"1.4\"/>");
                    }
                }
            }

            foreach (var row in levels)
            {
                foreach (BPlusNode n in row)
                {
                    if (!n.IsLeaf || n.NextLeaf == null) continue;
                    if (!rects.TryGetValue(n, out var r1) || !rects.TryGetValue(n.NextLeaf, out var r2)) continue;
                    int midY = r1.y + r1.h / 2;
                    sb.Append($"<line x1=\"{r1.x + r1.w}\" y1=\"{midY}\" x2=\"{r2.x}\" y2=\"{midY}\" stroke=\"#2e7d32\" stroke-width=\"1.6\" stroke-dasharray=\"5 4\"/>");
                }
            }

            foreach (var kv in rects)
            {
                BPlusNode n = kv.Key;
                var r = kv.Value;
                string fill = n.IsLeaf ? "#d6f0e0" : "#e0eaf8";
                string text = EscapeXml(n.Keys.Count == 0 ? "[empty]" : string.Join(" | ", n.Keys));
                sb.Append($"<rect x=\"{r.x}\" y=\"{r.y}\" width=\"{r.w}\" height=\"{r.h}\" fill=\"{fill}\" stroke=\"#1e3250\" stroke-width=\"1.5\"/>");
                sb.Append($"<text x=\"{r.x + r.w / 2}\" y=\"{r.y + r.h / 2 + 4}\" text-anchor=\"middle\" fill=\"#0f172a\" font-family=\"Segoe UI,sans-serif\" font-size=\"11\" font-weight=\"700\">{text}</text>");
            }

            sb.Append("</svg>");
            return sb.ToString();
        }

        private static string EscapeXml(string s) =>
            s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

        private static string BuildHtmlPage(List<DatasetBundle> bundles, string jsonPayload)
        {
            string embeddedJson = jsonPayload.Replace("</", "<\\/");

            return $$"""
<!doctype html>
<html lang="ru">
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1" />
  <title>Lab 8 — Variant 25 (BST, B+ m=12, Red-Black)</title>
  <style>
    body { margin: 0; font-family: system-ui, -apple-system, Segoe UI, Roboto, sans-serif; background: #f8fafc; color: #0f172a; }
    header { display: flex; flex-wrap: wrap; gap: 12px; align-items: center; padding: 12px 16px; background: #e2e8f0; border-bottom: 1px solid #cbd5e1; }
    select, button { padding: 6px 10px; font-size: 14px; border-radius: 6px; border: 1px solid #94a3b8; background: #fff; cursor: pointer; }
    .layout { display: grid; grid-template-columns: 1fr 430px; min-height: calc(100vh - 58px); }
    .canvas { padding: 16px; overflow: auto; background: #fff; }
    aside { border-left: 1px solid #cbd5e1; background: #f8fafc; padding: 14px; overflow: auto; }
    pre { margin: 0; white-space: pre-wrap; font-family: Consolas, monospace; font-size: 12.5px; line-height: 1.45; }
    @media (max-width: 960px) { .layout { grid-template-columns: 1fr; } aside { border-left: 0; border-top: 1px solid #cbd5e1; } }
  </style>
</head>
<body>
  <header>
    <strong>Lab 8 — Variant 25</strong>
    <label>Seed: <select id="seedSelect"></select></label>
    <button id="nextSeedBtn" type="button">Следующий набор</button>
    <label>Вид:
      <select id="viewSelect">
        <option value="bst">1. BST / Binary Tree</option>
        <option value="neg">2. Negative Balanced Tree</option>
        <option value="pos">3. Non-Negative Balanced Tree</option>
        <option value="strict">4. Strict Binary Tree</option>
        <option value="bplus">5. B+ Tree (m = 12)</option>
        <option value="rb">6. Red-Black Tree</option>
      </select>
    </label>
  </header>
  <div class="layout">
    <div id="svgHost" class="canvas"></div>
    <aside><pre id="reportHost"></pre></aside>
  </div>
  <script>
    const DATA = {{embeddedJson}};
    const seedSelect = document.getElementById('seedSelect');
    const viewSelect = document.getElementById('viewSelect');
    const nextSeedBtn = document.getElementById('nextSeedBtn');
    const svgHost = document.getElementById('svgHost');
    const reportHost = document.getElementById('reportHost');

    DATA.forEach((d, idx) => {
      const opt = document.createElement('option');
      opt.value = String(idx);
      opt.textContent = `seed=${d.Seed ?? d.seed}`;
      seedSelect.appendChild(opt);
    });

    function pick(obj, ...keys) {
      for (const k of keys) {
        if (obj && obj[k] !== undefined && obj[k] !== null) return obj[k];
      }
      return undefined;
    }

    function renderReport(a) {
      if (!a) {
        reportHost.textContent = 'Нет данных анализа (a is undefined).';
        return;
      }

      const seed = pick(a, 'Seed', 'seed') ?? '?';
      const rawValues = pick(a, 'RawValues', 'rawValues') ?? [];
      const sum = pick(a, 'Sum', 'sum') ?? 0;
      const avg = Number(pick(a, 'Average', 'average') ?? 0).toFixed(2);
      const prod3 = pick(a, 'ProductMult3', 'productMult3') ?? 'none';
      const countX = pick(a, 'CountX', 'countX') ?? 0;
      const maxVal = pick(a, 'MaxValue', 'maxValue') ?? 0;
      const maxCnt = pick(a, 'MaxCount', 'maxCount') ?? 0;
      const hasDup = pick(a, 'HasDuplicates', 'hasDuplicates') ?? false;
      const maxFreq = pick(a, 'MaxFrequency', 'maxFrequency') ?? 0;
      const isSym = pick(a, 'IsSymmetric', 'isSymmetric') ?? false;
      const isBst = pick(a, 'IsBst', 'isBst') ?? false;
      const rbInv = pick(a, 'RbInvariants', 'rbInvariants') ?? 'unknown';
      const leaves = pick(a, 'BstLeavesSorted', 'bstLeavesSorted') ?? [];
      const negCnt = pick(a, 'NegCount', 'negCount') ?? 0;
      const posCnt = pick(a, 'PosCount', 'posCount') ?? 0;
      const diffCnt = pick(a, 'UnequalSubtreeCountNodes', 'unequalSubtreeCountNodes') ?? [];
      const diffH = pick(a, 'UnequalSubtreeHeightNodes', 'unequalSubtreeHeightNodes') ?? [];
      const minSum = pick(a, 'MinWeightSum', 'minWeightSum') ?? 0;
      const paths = pick(a, 'MinWeightRootToLeafPaths', 'minWeightRootToLeafPaths') ?? [];
      const lastPos = pick(a, 'LastPositiveLevel', 'lastPositiveLevel') ?? -1;
      const oddSum = pick(a, 'OddLevelsSum', 'oddLevelsSum') ?? 0;
      const minPath = pick(a, 'MinLeafToLeafPath', 'minLeafToLeafPath') ?? 0;
      const maxPath = pick(a, 'MaxLeafToLeafPath', 'maxLeafToLeafPath') ?? 0;
      const removed = pick(a, 'RemovedForStrictBinary', 'removedForStrictBinary') ?? 0;
      const levels = pick(a, 'LevelStats', 'levelStats') ?? [];
      const inOrd = pick(a, 'InOrder', 'inOrder') ?? [];
      const preOrd = pick(a, 'PreOrder', 'preOrder') ?? [];
      const postOrd = pick(a, 'PostOrder', 'postOrder') ?? [];

      const lines = [
        `Variant 25 | seed=${seed}, n=35, D=[-15;78], X=45, m=12`,
        `Values: ${rawValues.join(', ')}`,
        '',
        `Sum: ${sum}`,
        `Average (double): ${avg}`,
        `Product % 3 (BigInteger): ${prod3}`,
        `Count(X=45): ${countX}`,
        `Max: ${maxVal} (count: ${maxCnt})`,
        `Has duplicates: ${hasDup}, max freq: ${maxFreq}`,
        `Is symmetric: ${isSym}`,
        `Is BST: ${isBst}`,
        `RB invariants: ${rbInv}`,
        `BST leaves (asc): ${leaves.join(', ')}`,
        `Balanced sets: neg=${negCnt}, non-neg=${posCnt}`,
        `Diff count nodes: ${diffCnt.join(', ')}`,
        `Diff height nodes: ${diffH.join(', ')}`,
        `Min root->leaf sum: ${minSum}`,
        ...paths.map(p => '  path: ' + p.join(' -> ')),
        `Last positive level: ${lastPos}`,
        `Odd levels sum: ${oddSum}`,
        `Leaf-to-leaf path: min=${minPath}, max=${maxPath}`,
        `Removed for strict binary: ${removed}`,
        '',
        'Levels:',
        ...levels.map(s => '  ' + s),
        '',
        'In-order:   ' + inOrd.join(' '),
        'Pre-order:  ' + preOrd.join(' '),
        'Post-order: ' + postOrd.join(' ')
      ];
      reportHost.textContent = lines.join('\n');
    }

    function update() {
      const bundle = DATA[Number(seedSelect.value) || 0];
      const view = viewSelect.value;
      const svgs = bundle.Svgs || bundle.svgs || {};
      const analysis = bundle.Analysis || bundle.analysis;
      svgHost.innerHTML = svgs[view] || '';
      renderReport(analysis);
    }

    seedSelect.addEventListener('change', update);
    viewSelect.addEventListener('change', update);
    nextSeedBtn.addEventListener('click', () => {
      seedSelect.value = String((Number(seedSelect.value) + 1) % DATA.length);
      update();
    });

    update();
  </script>
</body>
</html>
""";
        }
    }
}