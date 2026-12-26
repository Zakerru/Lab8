using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Windows.Forms;

namespace Lab8
{
    internal static class Program
    {
        private const int NodeCount = 35;
        private const int MinRange = -15;
        private const int MaxRange = 78;
        private const int TargetX = 45;
        private const int BPlusOrder = 12;

        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new TreeLabForm());
        }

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
        }

        private sealed class AnalysisResult
        {
            public List<int> RawValues = new List<int>();
            public long Sum;
            public BigInteger ProductMult3 = BigInteger.One;
            public bool HasMult3;
            public double Average;
            public int CountX;
            public int MaxValue;
            public int MaxCount;
            public bool HasDuplicates;
            public int MaxFrequency;
            public bool IsSymmetric;
            public bool IsBst;
            public List<int> BstLeavesSorted = new List<int>();
            public List<int> UnequalSubtreeCountNodes = new List<int>();
            public List<int> UnequalSubtreeHeightNodes = new List<int>();
            public List<List<int>> MinWeightRootToLeafPaths = new List<List<int>>();
            public int MinWeightSum;
            public int LastPositiveLevel = -1;
            public List<string> LevelStats = new List<string>();
            public long OddLevelsSum;
            public int MinLeafToLeafPath;
            public int MaxLeafToLeafPath;
            public int RemovedForStrictBinary;
            public List<int> InOrder = new List<int>();
            public List<int> PostOrder = new List<int>();
            public List<int> PreOrder = new List<int>();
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

        private static AnalysisResult Analyze(TreeNode? root, List<int> values)
        {
            AnalysisResult res = new AnalysisResult { RawValues = new List<int>(values) };
            if (root == null || values.Count == 0) return res;

            res.Sum = values.Sum(x => (long)x);
            res.Average = (double)res.Sum / values.Count;
            res.CountX = values.Count(x => x == TargetX);
            res.MaxValue = values.Max();
            res.MaxCount = values.Count(x => x == res.MaxValue);

            Dictionary<int, int> freq = new Dictionary<int, int>();
            foreach (int v in values)
            {
                freq[v] = freq.TryGetValue(v, out int c) ? c + 1 : 1;
                if (v % 3 == 0)
                {
                    res.ProductMult3 *= new BigInteger(v);
                    res.HasMult3 = true;
                }
            }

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

            TreeNode? pruned = CloneTree(root);
            int removed = 0;
            PruneToStrictBinary(pruned, ref removed);
            res.RemovedForStrictBinary = removed;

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

        private sealed class TreeLabForm : Form
        {
            private readonly Random _rng = new Random();
            private readonly ComboBox _viewSelector;
            private readonly RichTextBox _reportBox;
            private readonly DoubleBufferedPanel _canvas;

            private TreeNode? _bstRoot;
            private TreeNode? _negBalancedRoot;
            private TreeNode? _posBalancedRoot;
            private TreeNode? _strictRoot;
            private BPlusTree _bPlus = new BPlusTree(BPlusOrder);
            private RedBlackTree _rbTree = new RedBlackTree();
            private AnalysisResult _analysis = new AnalysisResult();

            public TreeLabForm()
            {
                Text = "Lab 8 - Variant 25 (BST, B+ m=12, Red-Black)";
                Size = new Size(1340, 820);
                StartPosition = FormStartPosition.CenterScreen;

                Panel top = new Panel { Dock = DockStyle.Top, Height = 48, BackColor = Color.FromArgb(242, 245, 249) };
                Button btnRegen = new Button { Text = "Regenerate (35)", Location = new Point(12, 10), Size = new Size(125, 28) };
                btnRegen.Click += (_, _) => BuildAll();

                Label lblMode = new Label { Text = "View:", Location = new Point(150, 16), AutoSize = true };
                _viewSelector = new ComboBox
                {
                    Location = new Point(195, 12),
                    Size = new Size(230, 28),
                    DropDownStyle = ComboBoxStyle.DropDownList
                };
                _viewSelector.Items.AddRange(new object[]
                {
                    "1. BST / Binary Tree",
                    "2. Negative Balanced Tree",
                    "3. Non-Negative Balanced Tree",
                    "4. Strict Binary Tree",
                    "5. B+ Tree (m = 12)",
                    "6. Red-Black Tree"
                });
                _viewSelector.SelectedIndex = 0;
                _viewSelector.SelectedIndexChanged += (_, _) =>
                    {
                        if (_canvas != null)
                        {
                            _canvas.Invalidate();
                        }
                    };

                top.Controls.AddRange(new Control[] { btnRegen, lblMode, _viewSelector });

                _canvas = new DoubleBufferedPanel
                {
                    Dock = DockStyle.Fill,
                    BackColor = Color.White,
                    AutoScroll = true
                };
                _canvas = new DoubleBufferedPanel { Dock = DockStyle.Fill, BackColor = Color.White };
                _canvas.Paint += OnCanvasPaint;

                _reportBox = new RichTextBox
                {
                    Dock = DockStyle.Right,
                    Width = 430,
                    ReadOnly = true,
                    Font = new Font("Consolas", 9f),
                    BackColor = Color.FromArgb(250, 251, 253)
                };

                Controls.Add(_canvas);
                Controls.Add(_reportBox);
                Controls.Add(top);

                BuildAll();
            }

            private void BuildAll()
            {
                List<int> values = new List<int>(NodeCount);
                for (int i = 0; i < NodeCount; i++)
                {
                    values.Add(_rng.Next(MinRange, MaxRange + 1));
                }

                _bstRoot = null;
                _bPlus = new BPlusTree(BPlusOrder);
                foreach (int v in values)
                {
                    _bstRoot = InsertBst(_bstRoot, v);
                    _bPlus.Insert(v);
                }

                int[] neg = values.Where(x => x < 0).OrderBy(x => x).ToArray();
                int[] nonNeg = values.Where(x => x >= 0).OrderBy(x => x).ToArray();
                _negBalancedRoot = BuildBalancedFromSorted(neg, 0, neg.Length - 1);
                _posBalancedRoot = BuildBalancedFromSorted(nonNeg, 0, nonNeg.Length - 1);

                _strictRoot = CloneTree(_bstRoot);
                int removed = 0;
                _strictRoot = PruneToStrictBinary(_strictRoot, ref removed);

                _rbTree = RedBlackTree.FromBPlus(_bPlus);
                _analysis = Analyze(_bstRoot, values);
                _analysis.RemovedForStrictBinary = removed;

                RenderReport(neg.Length, nonNeg.Length);
                _canvas.Invalidate();
            }

            private void RenderReport(int negCount, int posCount)
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine($"Variant 25 | n={NodeCount}, D=[{MinRange};{MaxRange}], X={TargetX}, m={BPlusOrder}");
                sb.AppendLine($"Values: {string.Join(", ", _analysis.RawValues)}");
                sb.AppendLine();
                sb.AppendLine($"Sum: {_analysis.Sum}");
                sb.AppendLine($"Average (double): {_analysis.Average:F2}");
                sb.AppendLine($"Product % 3 (BigInteger): {(_analysis.HasMult3 ? _analysis.ProductMult3.ToString() : "none")}");
                sb.AppendLine($"Count(X={TargetX}): {_analysis.CountX}");
                sb.AppendLine($"Max: {_analysis.MaxValue} (count: {_analysis.MaxCount})");
                sb.AppendLine($"Has duplicates: {_analysis.HasDuplicates}, max freq: {_analysis.MaxFrequency}");
                sb.AppendLine($"Is symmetric: {_analysis.IsSymmetric}");
                sb.AppendLine($"Is BST: {_analysis.IsBst}");
                sb.AppendLine($"BST leaves (asc): {string.Join(", ", _analysis.BstLeavesSorted)}");
                sb.AppendLine($"Balanced sets: neg={negCount}, non-neg={posCount}");
                sb.AppendLine($"Diff count nodes: {string.Join(", ", _analysis.UnequalSubtreeCountNodes)}");
                sb.AppendLine($"Diff height nodes: {string.Join(", ", _analysis.UnequalSubtreeHeightNodes)}");
                sb.AppendLine($"Min root->leaf sum: {_analysis.MinWeightSum}");
                foreach (var p in _analysis.MinWeightRootToLeafPaths)
                {
                    sb.AppendLine("  path: " + string.Join(" -> ", p));
                }
                sb.AppendLine($"Last positive level: {_analysis.LastPositiveLevel}");
                sb.AppendLine($"Odd levels sum: {_analysis.OddLevelsSum}");
                sb.AppendLine($"Leaf-to-leaf path: min={_analysis.MinLeafToLeafPath}, max={_analysis.MaxLeafToLeafPath}");
                sb.AppendLine($"Removed for strict binary: {_analysis.RemovedForStrictBinary}");
                sb.AppendLine();
                sb.AppendLine("Levels:");
                foreach (string s in _analysis.LevelStats) sb.AppendLine("  " + s);
                sb.AppendLine();
                sb.AppendLine("In-order:   " + string.Join(" ", _analysis.InOrder));
                sb.AppendLine("Pre-order:  " + string.Join(" ", _analysis.PreOrder));
                sb.AppendLine("Post-order: " + string.Join(" ", _analysis.PostOrder));

                _reportBox.Text = sb.ToString();
            }

            private void OnCanvasPaint(object? sender, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(_canvas.AutoScrollPosition.X, _canvas.AutoScrollPosition.Y);

                int mode = _viewSelector.SelectedIndex;
                if (mode == 4)
                {
                    DrawBPlus(g, _bPlus.Root);
                    return;
                }

                if (mode == 5)
                {
                    DrawRbTreeLayout(g, _rbTree.Root);
                    return;
                }

                TreeNode? root = mode switch
                {
                    1 => _negBalancedRoot,
                    2 => _posBalancedRoot,
                    3 => _strictRoot,
                    _ => _bstRoot
                };

                DrawBinaryTreeLayout(g, root);
            }
            private void DrawBinaryTreeLayout(Graphics g, TreeNode? root)
                {
                    if (root == null)
                    {
                        _canvas.AutoScrollMinSize = Size.Empty;
                        return;
                    }

                    const int stepX = 54;
                    const int stepY = 74;
                    const int pad = 40;

                    var pos = new Dictionary<TreeNode, Point>();
                    int nextSlot = 0;
                    int maxDepth = 0;

                    void Assign(TreeNode? n, int depth)
                    {
                        if (n == null) return;
                        if (depth > maxDepth) maxDepth = depth;
                        Assign(n.Left, depth + 1);
                        pos[n] = new Point(pad + nextSlot * stepX, pad + depth * stepY);
                        nextSlot++;
                        Assign(n.Right, depth + 1);
                    }

                    Assign(root, 0);
                    _canvas.AutoScrollMinSize = new Size(pad * 2 + Math.Max(1, nextSlot) * stepX, pad * 2 + (maxDepth + 1) * stepY);

                    using Pen linePen = new Pen(Color.SlateGray, 1.5f);
                    foreach (var kv in pos)
                    {
                        TreeNode n = kv.Key;
                        Point p = kv.Value;
                        if (n.Left != null && pos.TryGetValue(n.Left, out Point pl)) g.DrawLine(linePen, p, pl);
                        if (n.Right != null && pos.TryGetValue(n.Right, out Point pr)) g.DrawLine(linePen, p, pr);
                    }

                    foreach (var kv in pos)
                    {
                        DrawCircleNode(g, kv.Value.X, kv.Value.Y, kv.Key.Value.ToString(), Color.FromArgb(45, 108, 223), Color.White);
                    }
                }

            private void DrawRbTreeLayout(Graphics g, RbNode? root)
            {
                if (root == null)
                {
                    _canvas.AutoScrollMinSize = Size.Empty;
                    return;
                }

                const int stepX = 54;
                const int stepY = 74;
                const int pad = 40;

                var pos = new Dictionary<RbNode, Point>();
                int nextSlot = 0;
                int maxDepth = 0;

                void Assign(RbNode? n, int depth)
                {
                    if (n == null) return;
                    if (depth > maxDepth) maxDepth = depth;
                    Assign(n.Left, depth + 1);
                    pos[n] = new Point(pad + nextSlot * stepX, pad + depth * stepY);
                    nextSlot++;
                    Assign(n.Right, depth + 1);
                }

                Assign(root, 0);
                _canvas.AutoScrollMinSize = new Size(pad * 2 + Math.Max(1, nextSlot) * stepX, pad * 2 + (maxDepth + 1) * stepY);

                using Pen linePen = new Pen(Color.DimGray, 1.5f);
                foreach (var kv in pos)
                {
                    RbNode n = kv.Key;
                    Point p = kv.Value;
                    if (n.Left != null && pos.TryGetValue(n.Left, out Point pl)) g.DrawLine(linePen, p, pl);
                    if (n.Right != null && pos.TryGetValue(n.Right, out Point pr)) g.DrawLine(linePen, p, pr);
                }

                foreach (var kv in pos)
                {
                    Color fill = kv.Key.Color == RbColor.Red ? Color.FromArgb(215, 58, 74) : Color.FromArgb(36, 41, 47);
                    DrawCircleNode(g, kv.Value.X, kv.Value.Y, kv.Key.Value.ToString(), fill, Color.White);
                }
            }

            private void DrawBinaryTree(Graphics g, TreeNode? node, int left, int right, int y)
            {
                if (node == null) return;
                int x = (left + right) / 2;
                int nextY = y + 66;
                using Pen linePen = new Pen(Color.SlateGray, 1.5f);

                if (node.Left != null)
                {
                    g.DrawLine(linePen, x, y, (left + x) / 2, nextY);
                    DrawBinaryTree(g, node.Left, left, x, nextY);
                }
                if (node.Right != null)
                {
                    g.DrawLine(linePen, x, y, (x + right) / 2, nextY);
                    DrawBinaryTree(g, node.Right, x, right, nextY);
                }

                DrawCircleNode(g, x, y, node.Value.ToString(), Color.FromArgb(45, 108, 223), Color.White);
            }

            private void DrawRbTree(Graphics g, RbNode? node, int left, int right, int y)
            {
                if (node == null) return;
                int x = (left + right) / 2;
                int nextY = y + 66;
                using Pen linePen = new Pen(Color.DimGray, 1.5f);

                if (node.Left != null)
                {
                    g.DrawLine(linePen, x, y, (left + x) / 2, nextY);
                    DrawRbTree(g, node.Left, left, x, nextY);
                }
                if (node.Right != null)
                {
                    g.DrawLine(linePen, x, y, (x + right) / 2, nextY);
                    DrawRbTree(g, node.Right, x, right, nextY);
                }

                Color fill = node.Color == RbColor.Red ? Color.FromArgb(215, 58, 74) : Color.FromArgb(36, 41, 47);
                DrawCircleNode(g, x, y, node.Value.ToString(), fill, Color.White);
            }

            private void DrawBPlus(Graphics g, BPlusNode root)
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

    const int padX = 32;
    const int padY = 40;
    const int levelGapY = 128;
    const int boxGapX = 28;
    const int boxH = 40;

    using Font font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
    using Pen borderPen = new Pen(Color.FromArgb(30, 50, 80), 1.5f);
    using Pen linkPen = new Pen(Color.FromArgb(120, 140, 170), 1.4f);
    using Pen leafLinkPen = new Pen(Color.FromArgb(46, 125, 50), 1.5f) { DashStyle = DashStyle.Dash };

    var rects = new Dictionary<BPlusNode, Rectangle>();
    int maxRowRight = 0;

    for (int d = 0; d < levels.Count; d++)
    {
        var row = levels[d];
        int y = padY + d * levelGapY;
        int curX = padX;

        for (int i = 0; i < row.Count; i++)
        {
            BPlusNode n = row[i];
            string text = n.Keys.Count == 0 ? "[empty]" : string.Join(" | ", n.Keys);
            Size textSize = TextRenderer.MeasureText(text, font);
            int boxW = Math.Max(84, textSize.Width + 24);

            Rectangle rect = new Rectangle(curX, y, boxW, boxH);
            rects[n] = rect;
            curX += boxW + boxGapX;
        }

        if (curX > maxRowRight) maxRowRight = curX;
    }

    int totalW = Math.Max(_canvas.ClientSize.Width, maxRowRight + padX);
    int totalH = Math.Max(_canvas.ClientSize.Height, padY * 2 + levels.Count * levelGapY);
    _canvas.AutoScrollMinSize = new Size(totalW, totalH);

    // Связи родитель -> потомки
    foreach (var row in levels)
    {
        foreach (BPlusNode parent in row)
        {
            if (!rects.TryGetValue(parent, out Rectangle pr)) continue;
            Point pBottom = new Point(pr.X + pr.Width / 2, pr.Bottom);

            foreach (BPlusNode child in parent.Children)
            {
                if (rects.TryGetValue(child, out Rectangle cr))
                {
                    Point cTop = new Point(cr.X + cr.Width / 2, cr.Top);
                    g.DrawLine(linkPen, pBottom, cTop);
                }
            }
        }
    }

    // Связи между листьями (NextLeaf)
    foreach (var row in levels)
    {
        foreach (BPlusNode n in row)
        {
            if (n.IsLeaf && n.NextLeaf != null &&
                rects.TryGetValue(n, out Rectangle r1) &&
                rects.TryGetValue(n.NextLeaf, out Rectangle r2))
            {
                int midY = r1.Y + r1.Height / 2;
                g.DrawLine(leafLinkPen, r1.Right, midY, r2.Left, midY);
            }
        }
    }

    // Отрисовка самих узлов
    using StringFormat sf = new StringFormat
    {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center
    };

    foreach (var kv in rects)
    {
        BPlusNode n = kv.Key;
        Rectangle rect = kv.Value;
        string text = n.Keys.Count == 0 ? "[empty]" : string.Join(" | ", n.Keys);

        using SolidBrush fill = new SolidBrush(n.IsLeaf
            ? Color.FromArgb(214, 240, 224)
            : Color.FromArgb(224, 234, 248));
        g.FillRectangle(fill, rect);
        g.DrawRectangle(borderPen, rect);
        g.DrawString(text, font, Brushes.Black, rect, sf);
    }
}

            private static void DrawCircleNode(Graphics g, int x, int y, string text, Color fill, Color fore)
            {
                const int r = 17;
                Rectangle rect = new Rectangle(x - r, y - r, r * 2, r * 2);
                using SolidBrush b = new SolidBrush(fill);
                using Pen p = new Pen(Color.Black, 1.2f);
                using Font f = new Font("Segoe UI", 8.5f, FontStyle.Bold);
                using StringFormat sf = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                g.FillEllipse(b, rect);
                g.DrawEllipse(p, rect);
                g.DrawString(text, f, new SolidBrush(fore), rect, sf);
            }
        }

        private sealed class DoubleBufferedPanel : Panel
        {
            public DoubleBufferedPanel() => DoubleBuffered = true;
        }
    }
}