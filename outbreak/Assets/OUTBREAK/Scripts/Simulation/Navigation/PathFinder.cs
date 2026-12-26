using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>Who is asking for a way.</summary>
    public sealed class PathAgent
    {
        public float radius = 0.2f, height = 0.7f;
        /// <summary>Goes up wherever others can only drop down.</summary>
        public bool climbsAnything;
        public bool canClimb = true, canHop = true, canSwim = true;
        /// <summary>What a device in the way costs: 0 = it stands open, more = it takes time, infinity = no way through.</summary>
        public Func<int, float> device;
        /// <summary>Extra cost of a node: danger, spores, a smell.</summary>
        public Func<int, float> extra;
    }

    /// <summary>A* over the navigation graph. Reuses its memory, so asking often costs no garbage.</summary>
    public sealed class PathFinder
    {
        public readonly NavGraph graph;
        readonly float[] cost, total; readonly int[] from, seen; readonly int[] heap; int heapCount, stamp;
        readonly List<int> goals = new List<int>();
        public int Expanded { get; private set; }

        public PathFinder(NavGraph graph)
        {
            this.graph = graph; int n = graph.Count; cost = new float[n]; total = new float[n]; from = new int[n]; seen = new int[n]; heap = new int[n * 4 + 16];
        }

        public bool Find(int start, int goal, PathAgent agent, List<int> path, float maxCost = 400)
        {
            path?.Clear(); if (start < 0 || goal < 0) return false; if (start == goal) { path?.Add(start); return true; }
            Vec3 end = graph.nodes[goal].position; stamp++; heapCount = 0; Expanded = 0;
            cost[start] = 0; total[start] = Vec3.Distance(graph.nodes[start].position, end); from[start] = -1; seen[start] = stamp; Push(start);
            while (heapCount > 0)
            {
                int i = Pop(); if (i == goal) { if (path != null) { for (int k = goal; k >= 0; k = from[k]) path.Add(k); path.Reverse(); } return true; }
                Expanded++; float here = cost[i]; if (here > maxCost) return false;
                Relax(i, here, agent, end);
            }
            return false;
        }

        /// <summary>Walking distances from one place to everywhere within reach. Read them with CostTo.</summary>
        public void Flood(int start, PathAgent agent, float maxCost = 400)
        {
            stamp++; heapCount = 0; if (start < 0) return; cost[start] = total[start] = 0; from[start] = -1; seen[start] = stamp; Push(start);
            while (heapCount > 0) { int i = Pop(); if (cost[i] > maxCost) return; Relax(i, cost[i], agent, null); }
        }
        public float CostTo(int node) => node >= 0 && seen[node] == stamp ? cost[node] : float.PositiveInfinity;

        void Relax(int i, float here, PathAgent agent, Vec3? end)
        {
            foreach (NavEdge e in graph.Edges(i)) Try(i, here, e, agent, end);
            if (agent.climbsAnything) foreach (NavEdge e in graph.Claws(i)) Try(i, here, e, agent, end);
        }

        void Try(int i, float here, in NavEdge e, PathAgent agent, Vec3? end)
        {
            if (e.kind == EdgeKind.Climb && !agent.canClimb || e.kind == EdgeKind.Hop && !agent.canHop || e.kind == EdgeKind.Swim && !agent.canSwim) return;
            ref NavNode n = ref graph.nodes[e.to];
            if (n.clear < agent.radius - 0.01f || n.headroom < agent.height) return;
            float c = here + e.cost; if (e.device >= 0 && agent.device != null) { c += agent.device(e.device); if (c > 1e6f) return; }
            if (agent.extra != null) c += agent.extra(e.to);
            if (seen[e.to] == stamp && cost[e.to] <= c) return;
            seen[e.to] = stamp; cost[e.to] = c; total[e.to] = c + (end.HasValue ? Vec3.Distance(n.position, end.Value) * Greed : 0); from[e.to] = i; Push(e.to);
        }
        /// <summary>Above 1 the search looks at far fewer places and the way found is at most this much longer.</summary>
        const float Greed = 1.15f;

        void Push(int v)
        {
            if (heapCount >= heap.Length) return; int i = heapCount++;
            while (i > 0) { int p = (i - 1) >> 1; if (total[heap[p]] <= total[v]) break; heap[i] = heap[p]; i = p; }
            heap[i] = v;
        }
        int Pop()
        {
            int top = heap[0], v = heap[--heapCount], i = 0;
            while (true) { int c = i * 2 + 1; if (c >= heapCount) break; if (c + 1 < heapCount && total[heap[c + 1]] < total[heap[c]]) c++; if (total[heap[c]] >= total[v]) break; heap[i] = heap[c]; i = c; }
            heap[i] = v; return top;
        }
    }
}
