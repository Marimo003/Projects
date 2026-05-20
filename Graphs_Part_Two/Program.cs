﻿using System;
using System.Collections.Generic;
using System.Linq;


//
//  Assignment 1 - Graphs PB
//  Course COIS-3020H
//  names:Abdul-Wahab Imran, Aadit Chadda, 0784435, Drew Ragier,


namespace DirectedGraphAdjacencyList
{
    // ---------------------------------------------------------
    // EDGE CLASS (Given)
    // ---------------------------------------------------------
    public class Edge<T>
    {
        public Vertex<T> AdjVertex { get; set; }
        public int Cost { get; set; }

        public Edge(Vertex<T> vertex, int cost)
        {
            AdjVertex = vertex;
            Cost = cost;
        }
    }

    // ---------------------------------------------------------
    // VERTEX CLASS (Given)
    // ---------------------------------------------------------
    public class Vertex<T>
    {
        public T Name { get; set; }
        public bool Visited { get; set; }
        public bool IsRequired { get; set; }   // Course required or not
        public bool Completed { get; set; }    // Course completed or not
        public List<Edge<T>> E { get; set; }   // Adjacency list
        public int Depth { get; set; } = 0;       // Stores the depth (longest prereq chain)
        public int InDegree { get; set; } = 0;    // Number of prerequisites


        public Vertex(T name)
        {
            Name = name;
            Visited = false;
            IsRequired = false;  // Course can be required or not
            E = new List<Edge<T>>();
        }

        public int FindEdge(T name)
        {
            for (int i = 0; i < E.Count; i++)
            {
                if (E[i].AdjVertex.Name.Equals(name))
                    return i;
            }
            return -1;
        }
    }

    // ---------------------------------------------------------
    // INTERFACE (Given)
    // ---------------------------------------------------------
    public interface IDirectedGraph<T>
    {
        void AddCourse(T name);
        void RemoveCourse(T name);
        void AddEdge(T name1, T name2, int cost);
        void RemoveEdge(T name1, T name2);
    }

    // ---------------------------------------------------------
    // DIRECTED GRAPH CLASS
    // ---------------------------------------------------------
    public class DirectedGraph<T> : IDirectedGraph<T>
    {
        private readonly List<Vertex<T>> V = new List<Vertex<T>>();

        // ---------------------------------------------------------
        // FindCourse
        // Returns index of course or -1
        // ---------------------------------------------------------
        private int FindCourse(T name)
        {
            for (int i = 0; i < V.Count; i++)
                if (V[i].Name.Equals(name))
                    return i;

            return -1;
        }

        // ---------------------------------------------------------
        // Get Vertex
        // Returns the vertex object for a given course name
        // ---------------------------------------------------------
        private Vertex<T> GetVertex(T name)
        {
            int i = FindCourse(name);
            return i == -1 ? null : V[i];
        }

        // ---------------------------------------------------------
        // AddCourse
        // Adds new course (no duplicates allowed)
        // ---------------------------------------------------------
        public void AddCourse(T name)
        {
            if (FindCourse(name) != -1)
                return;  // already exists

            V.Add(new Vertex<T>(name));
        }

        // ---------------------------------------------------------
        // Helper: IsReachable
        // Used to prevent indirect self prerequisite (cycle)
        // ---------------------------------------------------------
        private bool IsReachable(Vertex<T> start, Vertex<T> target)
        {
            Stack<Vertex<T>> stack = new Stack<Vertex<T>>();
            HashSet<Vertex<T>> visited = new HashSet<Vertex<T>>();

            stack.Push(start);

            while (stack.Count > 0)
            {
                Vertex<T> current = stack.Pop();

                if (current == target)
                    return true;

                foreach (var edge in current.E)
                {
                    if (!visited.Contains(edge.AdjVertex))
                    {
                        visited.Add(edge.AdjVertex);
                        stack.Push(edge.AdjVertex);
                    }
                }
            }

            return false;
        }

        // ---------------------------------------------------------
        // Helper: IncomingEdges
        // Creates a list of the edges left in the branch of the graph 
        // we are traversing from the current node
        // ---------------------------------------------------------
        private List<(Vertex<T> From, Edge<T> Edge)> IncomingEdges(Vertex<T> to)
        {
            List<(Vertex<T>, Edge<T>)> incoming = new List<(Vertex<T>, Edge<T>)>();

            foreach (var vertex in V)
            {
                foreach (var edge in vertex.E)
                {
                    if (edge.AdjVertex == to)
                    {
                        incoming.Add((vertex, edge));
                    }
                }
            }

            return incoming;
        }

        // ---------------------------------------------------------
        // Helper: PropagateRequired
        // If a course becomes required,
        // all its prerequisites also become required
        // ---------------------------------------------------------
        private void PropagateRequiredFrom(Vertex<T> v)
        {
            // prerequisites + corequisites are "incoming edges" into v
            foreach (var (from, edge) in IncomingEdges(v))
            {
                if (!from.IsRequired)
                {
                    from.IsRequired = true;
                    PropagateRequiredFrom(from);
                }
            }

            // also treat coreqs as "symmetric": if v has a coreq outgoing, that partner becomes required too
            foreach (var e in v.E.Where(e => e.Cost == 0))
            {
                if (!e.AdjVertex.IsRequired)
                {
                    e.AdjVertex.IsRequired = true;
                    PropagateRequiredFrom(e.AdjVertex);
                }
            }
        }

        public bool UpdateCourseRequired(T name, bool required)
        {
            var v = GetVertex(name);
            if (v == null) return false;

            if (required)
            {
                if (!v.IsRequired)
                {
                    v.IsRequired = true;
                    PropagateRequiredFrom(v);
                }
                return true;
            }

            // trying to set NOT required:
            // allowed only if v is not a direct/indirect pre/co-req of ANY required course
            if (!v.IsRequired) return true; // already false

            // Temporarily set v false, then see if it gets "needed" by remaining required courses
            v.IsRequired = false;

            var stillRequiredRoots = V.Where(x => x.IsRequired).ToList();
            var needed = new HashSet<Vertex<T>>();

            foreach (var root in stillRequiredRoots)
                BuildClosureNeeded(root, needed);

            if (needed.Contains(v))
            {
                // revert
                v.IsRequired = true;
                return false;
            }

            return true;
        }

        private void BuildClosureNeeded(Vertex<T> course, HashSet<Vertex<T>> needed)
        {
            if (needed.Contains(course)) return;
            needed.Add(course);

            // incoming (prereq/coreq leading to course)
            foreach (var (from, edge) in IncomingEdges(course))
                BuildClosureNeeded(from, needed);

            // symmetric coreq partners (outgoing cost==0)
            foreach (var e in course.E.Where(e => e.Cost == 0))
                BuildClosureNeeded(e.AdjVertex, needed);
        }

        // ---------------------------------------------------------
        // AddEdge
        // Adds prerequisite relationship name1 -> name2
        // Requirement 1 and 3 handled here
        // ---------------------------------------------------------
        public void AddEdge(T name1, T name2, int cost)
        {
            int i = FindCourse(name1);
            int j = FindCourse(name2);

            if (i == -1 || j == -1)
                return;

            Vertex<T> start = V[i]; // prerequisite
            Vertex<T> end = V[j];   // main course

            // ❌ No direct self prerequisite
            if (start == end)
                return;

            // ❌ No indirect cycle
            if (IsReachable(end, start))
                return;

            // ❌ No duplicate edge
            if (start.FindEdge(name2) != -1)
                return;

            // Add edge
            start.E.Add(new Edge<T>(end, cost));

            // Requirement 1:
            // If the main course is required,
            // then the prerequisite must also be required
            if (end.IsRequired)
            {
                start.IsRequired = true;
                PropagateRequiredFrom(start);
            }
        }

        // ---------------------------------------------------------
        // RemoveEdge
        // Simply removes edge name1 -> name2
        // ---------------------------------------------------------
        public void RemoveEdge(T name1, T name2)
        {
            int i = FindCourse(name1);
            int j = FindCourse(name2);

            if (i == -1 || j == -1)
                return;

            Vertex<T> start = V[i];
            Vertex<T> end = V[j];

            start.E.RemoveAll(edge => edge.AdjVertex == end);
        }

        public void PrintEdges()
        {
            Console.WriteLine("Edges:");
            foreach (var from in V)
                foreach (var edge in from.E)
                    Console.WriteLine($"{from.Name} -> {edge.AdjVertex.Name}, cost={edge.Cost}");
        }

        public void PrintRequired()
        {
            Console.WriteLine("Required courses:");
            foreach (var v in V.Where(v => v.IsRequired))
                Console.WriteLine(v.Name);
        }

        // ---------------------------------------------------------
        // RemoveCourse
        // Requirement 2:
        // If B is removed,
        // its prerequisites connect to its dependents
        // ---------------------------------------------------------
        public void RemoveCourse(T name)
        {
            int index = FindCourse(name);
            if (index == -1)
                return;

            Vertex<T> B = V[index];

            List<Vertex<T>> prerequisites = new List<Vertex<T>>();
            List<Vertex<T>> dependents = new List<Vertex<T>>();

            // Find prerequisites (incoming edges)
            for (int i = 0; i < V.Count; i++)
            {
                foreach (var edge in V[i].E)
                {
                    if (edge.AdjVertex == B)
                        prerequisites.Add(V[i]);
                }
            }

            // Find dependents (outgoing edges)
            foreach (var edge in B.E)
                dependents.Add(edge.AdjVertex);

            // Connect prerequisites directly to dependents
            foreach (var p in prerequisites)
            {
                foreach (var d in dependents)
                {
                    if (p != d && p.FindEdge(d.Name) == -1)
                    {
                        if (!IsReachable(d, p)) // prevent cycle
                            p.E.Add(new Edge<T>(d, 1));
                    }
                }
            }

            // Remove edges pointing to B
            foreach (var v in V)
                v.E.RemoveAll(edge => edge.AdjVertex == B);

            // Remove B
            V.RemoveAt(index);
        }

        // ---------------------------------------------------------
        // Remaining methods (DFS, BFS, Print, etc.)
        // LEFT UNCHANGED AS REQUESTED
        // ---------------------------------------------------------

        public void SetRequired(T name, bool value)
        {
            int i = FindCourse(name);
            if (i > -1)
                V[i].IsRequired = value;
        }

        public int CountRequiredCourses()
        {
            int count = 0;
            for (int i = 0; i < V.Count; i++)
                if (V[i].IsRequired)
                    count++;

            return count;
        }
        //part b code 
        // ComputeDepth
        // Recursively compute the depth of a course based on prerequisites
        // Depth = longest chain of required courses before this course
        private int ComputeDepth(Vertex<T> v, Dictionary<Vertex<T>, int> memo, HashSet<Vertex<T>> visiting)
        {
            if (memo.ContainsKey(v)) return memo[v];

            if (visiting.Contains(v))
                throw new InvalidOperationException("Cycle detected in course prerequisites!");

            visiting.Add(v);

            int bestChild = 0;  // course that unlocks the most courses (deepest)

            foreach (var edge in v.E)
            {
                if (edge.Cost != 0) // prereq edges only (ignore coreq)
                {
                    // recalculating the best vertex to travel down
                    int childDepth = ComputeDepth(edge.AdjVertex, memo, visiting);
                    if (childDepth > bestChild)
                        bestChild = childDepth;
                }
            }

            visiting.Remove(v);

            int myDepth = bestChild + 1;
            memo[v] = myDepth;
            v.Depth = myDepth;

            return myDepth;
        }


        public int CourseCount() => V.Count;    // How many courses (vertices) are in the graph

        public void RecomputeDepths()
        {
            var memo = new Dictionary<Vertex<T>, int>();
            var visiting = new HashSet<Vertex<T>>();

            foreach (var v in V)
                ComputeDepth(v, memo, visiting);
        }

        public (List<T> Path, int Depth) GetLongestDepthPath()
        {
            RecomputeDepths();

            var start = V.OrderByDescending(x => x.Depth).FirstOrDefault();
            if (start == null) return (new List<T>(), 0);

            var path = new List<T>();
            var current = start;

            while (current != null)
            {
                path.Add(current.Name);

                // choose the outgoing prereq edge that leads to the deepest child
                var next = current.E
                    .Where(e => e.Cost != 0)
                    .OrderByDescending(e => e.AdjVertex.Depth)
                    .FirstOrDefault();

                current = next?.AdjVertex;
            }

            return (path, start.Depth);
        }

        public int GetDepthOf(T name)
        {
            var v = GetVertex(name);
            return v == null ? -1 : v.Depth;
        }

        public void PrintCourses()
        {
            RecomputeDepths();
            Console.WriteLine("Courses:");
            foreach (var v in V.OrderBy(x => x.Name))
            {
                Console.WriteLine($"  {v.Name} | Required={v.IsRequired} | Completed={v.Completed} | Depth={v.Depth}");
            }
        }

        // ScheduleDegree
        // Generates a semester plan to complete all required courses
        // Respects prerequisites and maximum courses per semester
        public void Schedule(int credits, int maxCoursesPerSemester)
        {
            int requiredCourses = CountRequiredCourses();

            // If you still need 8 required courses, but credits says 5, real life says you're taking 8.
            if (requiredCourses > credits)
                credits = requiredCourses;

            // reset completion
            foreach (var v in V)
                v.Completed = false;

            // recompute depths (used for sorting priority)
            RecomputeDepths();

            // Compute in-degree: number of prereqs blocking each course
            foreach (var v in V)
                v.InDegree = 0;

            foreach (var from in V)
                foreach (var edge in from.E)
                    if (edge.Cost != 0) // prereq only
                        edge.AdjVertex.InDegree++;

            // Start with required courses that have no prereqs
            List<Vertex<T>> available = V.Where(v => v.IsRequired && v.InDegree == 0 && !v.Completed).ToList();

            int semesterNumber = 1;
            int coursesLeftToTake = credits;

            while (available.Count > 0 && coursesLeftToTake > 0)
            {
                // deepest first = start-of-chain gets priority (your intended rule)
                available = available.OrderByDescending(c => c.Depth).ThenBy(c => c.Name).ToList();

                Console.WriteLine($"\nSemester {semesterNumber}:");

                int canTakeThisTerm = Math.Min(maxCoursesPerSemester, Math.Min(available.Count, coursesLeftToTake));

                for (int i = 0; i < canTakeThisTerm; i++)
                {
                    var course = available[i];
                    course.Completed = true;
                    coursesLeftToTake--;

                    Console.WriteLine($"Taking course: {course.Name} (Depth={course.Depth})");

                    // unlock dependent courses (course -> dependent)
                    foreach (var edge in course.E)
                    {
                        if (edge.Cost != 0)
                            edge.AdjVertex.InDegree--;
                    }
                }

                // rebuild available list for next term
                available = V.Where(v => v.IsRequired && !v.Completed && v.InDegree == 0).ToList();

                semesterNumber++;
            }

            if (coursesLeftToTake == 0)
                Console.WriteLine("\nReached required credits to take.");
            else
                Console.WriteLine("\nAll required courses completed (or no more available).");
        }


        // Calculates the minimum number of semesters required
        // Max(longest prerequisite chain, total required courses / max per semester)
        public int CalculateMinimumSemesters(int maxCoursesPerSemester = 5)
        {
            int longestChain = V.Max(v => v.Depth);
            int requiredCourses = V.Count(v => v.IsRequired);

            return Math.Max(longestChain, (int)Math.Ceiling((double)requiredCourses / maxCoursesPerSemester));
        }

    }

    class Program
    {
        static void Main(string[] args)
        {
            var g = new DirectedGraph<string>();

            // Optional: load a starter demo graph so menu isn't empty
            SeedDemo(g);

            while (true)
            {
                Console.WriteLine("\n================ MENU ================");
                Console.WriteLine("1) Add course");
                Console.WriteLine("2) Remove course");
                Console.WriteLine("3) Add edge (prereq/coreq)");
                Console.WriteLine("4) Remove edge");
                Console.WriteLine("5) Set course REQUIRED / NOT required");
                Console.WriteLine("6) Print courses (with required + depth)");
                Console.WriteLine("7) Print edges");
                Console.WriteLine("8) Show longest path + max depth");
                Console.WriteLine("9) Run schedule (prints courses per term)");
                Console.WriteLine("0) Exit");
                Console.WriteLine("======================================");
                Console.Write("Select: ");

                string choice = Console.ReadLine()?.Trim();

                switch (choice)
                {
                    case "1":
                        AddCourseUI(g);
                        break;

                    case "2":
                        RemoveCourseUI(g);
                        break;

                    case "3":
                        AddEdgeUI(g);
                        break;

                    case "4":
                        RemoveEdgeUI(g);
                        break;

                    case "5":
                        SetRequiredUI(g);
                        break;

                    case "6":
                        g.PrintCourses();
                        break;

                    case "7":
                        g.PrintEdges();
                        break;

                    case "8":
                        ShowLongestPathUI(g);
                        break;

                    case "9":
                        RunScheduleUI(g);
                        break;

                    case "0":
                        Console.WriteLine("Bye.");
                        return;

                    default:
                        Console.WriteLine("Invalid option. Try again.");
                        break;
                }
            }
        }

        // ---------------- UI HELPERS ----------------

        static void AddCourseUI(DirectedGraph<string> g)
        {
            Console.Write("Course name to add (e.g., COIS-3020): ");
            string name = Console.ReadLine()?.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                Console.WriteLine("No name entered.");
                return;
            }

            g.AddCourse(name);
            Console.WriteLine("Added (or already existed): " + name);
        }

        static void RemoveCourseUI(DirectedGraph<string> g)
        {
            Console.Write("Course name to remove: ");
            string name = Console.ReadLine()?.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                Console.WriteLine("No name entered.");
                return;
            }

            g.RemoveCourse(name);
            Console.WriteLine("Removed (if it existed): " + name);
        }

        static void AddEdgeUI(DirectedGraph<string> g)
        {
            Console.Write("From (prereq course): ");
            string from = Console.ReadLine()?.Trim();

            Console.Write("To (course that depends on prereq): ");
            string to = Console.ReadLine()?.Trim();

            Console.Write("Type (1 = prereq, 0 = coreq): ");
            string costStr = Console.ReadLine()?.Trim();

            if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to))
            {
                Console.WriteLine("Missing from/to.");
                return;
            }

            if (!int.TryParse(costStr, out int cost) || (cost != 0 && cost != 1))
            {
                Console.WriteLine("Invalid type. Use 1 for prereq or 0 for coreq.");
                return;
            }

            g.AddEdge(from, to, cost);

            if (cost == 1) Console.WriteLine($"Added prereq edge: {from} -> {to}");
            else Console.WriteLine($"Added coreq edge: {from} <-> {to}");
        }

        static void RemoveEdgeUI(DirectedGraph<string> g)
        {
            Console.Write("From: ");
            string from = Console.ReadLine()?.Trim();

            Console.Write("To: ");
            string to = Console.ReadLine()?.Trim();

            if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to))
            {
                Console.WriteLine("Missing from/to.");
                return;
            }

            g.RemoveEdge(from, to);
            Console.WriteLine($"Removed edge (if it existed): {from} -> {to}");
        }

        static void SetRequiredUI(DirectedGraph<string> g)
        {
            Console.Write("Course name: ");
            string name = Console.ReadLine()?.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                Console.WriteLine("No name entered.");
                return;
            }

            Console.Write("Required? (y/n): ");
            string yn = Console.ReadLine()?.Trim().ToLower();

            if (yn != "y" && yn != "n")
            {
                Console.WriteLine("Enter y or n.");
                return;
            }

            bool wantRequired = (yn == "y");

            // Use your smarter rule-based method
            bool ok = g.UpdateCourseRequired(name, wantRequired);

            if (!ok)
            {
                Console.WriteLine("Change rejected: that course is still needed by a required course.");
            }
            else
            {
                Console.WriteLine($"Set required={wantRequired} for {name}");
            }
        }

        static void ShowLongestPathUI(DirectedGraph<string> g)
        {
            g.RecomputeDepths();
            var (path, depth) = g.GetLongestDepthPath();

            Console.WriteLine("Max depth: " + depth);
            Console.WriteLine("Path: " + (path.Count == 0 ? "(none)" : string.Join(" -> ", path)));
        }

        static void RunScheduleUI(DirectedGraph<string> g)
        {
            Console.Write("Credits left (C): ");
            string cStr = Console.ReadLine()?.Trim();

            Console.Write("Max courses per semester (N): ");
            string nStr = Console.ReadLine()?.Trim();

            if (!int.TryParse(cStr, out int creditsLeft) || creditsLeft <= 0)
            {
                Console.WriteLine("Invalid credits.");
                return;
            }

            if (!int.TryParse(nStr, out int maxPerSemester) || maxPerSemester <= 0)
            {
                Console.WriteLine("Invalid max per semester.");
                return;
            }

            g.Schedule(creditsLeft, maxPerSemester);
        }

        // ---------------- DEMO SEED ----------------
        static void SeedDemo(DirectedGraph<string> g)
        {
            string[] courses =
            {
                "COIS-1010", "COIS-1020", "COIS-2020",
                "COIS-2240", "COIS-3020", "COIS-3380",
                "COIS-4400", "MATH-1000"
            };

            foreach (var c in courses)
                g.AddCourse(c);

            g.AddEdge("COIS-1010", "COIS-2020", 1);
            g.AddEdge("COIS-1020", "COIS-2020", 1);
            g.AddEdge("COIS-2020", "COIS-2240", 1);
            g.AddEdge("COIS-2020", "COIS-3020", 1);
            g.AddEdge("COIS-2240", "COIS-3380", 1);
            g.AddEdge("COIS-3020", "COIS-3380", 1);
            g.AddEdge("COIS-3380", "COIS-4400", 1);
            g.AddEdge("MATH-1000", "COIS-3020", 0);

            // pick a target required course
            g.UpdateCourseRequired("COIS-4400", true);
        }
    }

}