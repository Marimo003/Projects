﻿using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

//
//  Assignment 2 - Graphs p1
//  Course COIS-3020H
//  names:Abdul-Wahab Imran, Aadit Chadda, 0784435, Drew Ragier,

namespace DirectedGraphAdjacencyList
{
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

    //---------------------------------------------------------------------------------------------

    public class Vertex<T>
    {
        public T Name { get; set; }              // Vertex name
        public bool Visited { get; set; }
        public bool IsRequired { get; set; }     // D - Required/Not Required
        public List<Edge<T>> E { get; set; }     // List of adjacency vertices


        public Vertex(T name)
        {
            Name = name;
            Visited = false;
            IsRequired = false;            // D - Courses can be required or not
            E = new List<Edge<T>>();
        }

        // FindEdge
        // Returns the index of the given adjacent vertex in E; otherwise returns -1
        // Time complexity: O(n) where n is the number of vertices

        public int FindEdge(T name)
        {
            int i;
            for (i = 0; i < E.Count; i++)
            {
                if (E[i].AdjVertex.Name.Equals(name))
                    return i;
            }
            return -1;
        }
    }

    //---------------------------------------------------------------------------------------------

    public interface IDirectedGraph<T>
    {
        void AddCourse(T name);
        void RemoveCourse(T name);
        void AddEdge(T name1, T name2, int cost);
        void RemoveEdge(T name1, T name2);
    }

    //---------------------------------------------------------------------------------------------

    public class DirectedGraph<T> : IDirectedGraph<T>
    {
        private List<Vertex<T>> V;

        public DirectedGraph()
        {
            V = new List<Vertex<T>>();
        }

        //other variables that we think are needed for this assignment

        public bool Required { get; set; } = false;
        public bool Completed { get; set; } = false;
        public bool Taking { get; set; } = false;
        public bool Elective { get; set; } = false; //honestly may not need but will find out
        public bool CoRequisite { get; set; } = false; //may not need but will find out so just in case will have this here

        public int Credit { get; set; } = 0; //initialized to 0 since they wont have the credit unless it is completed

        public List<Edge<T>> Outgoing { get; } = new List<Edge<T>>();
        public List<Edge<T>> Incoming { get; } = new List<Edge<T>>();

        //array list for semesters using this for when we do scheduling
        List<int[]> semester = new List<int[]>();

        // FindVertex
        // Returns the index of the given vertex (if found); otherwise returns -1
        // Time complexity: O(n)

        private int FindCourse(T name)
        {
            for (int i = 0; i < V.Count; i++)
            {
                if (V[i].Name.Equals(name))
                    return i;
            }
            return -1;
        }
        // AddVertex
        // Adds the given vertex to the graph
        // Note: Duplicate vertices are not added
        // Time complexity: O(n) due to FindVertex
        public void AddCourse(T name)
        {
            if (FindCourse(name) != -1)
                return;

            V.Add(new Vertex<T>(name));
        }

        // RemoveVertex
        // Removes the given vertex and all incident edges from the graph
        // Note:  Nothing is done if the vertex does not exist
        // Time complexity: O(max(n,m)) where m is the number of edges

        public void RemoveCourse(T name)
        {
            int index = FindCourse(name);
            if (index == -1)
            {
                return;
            }

            // First check to see if the vertex is a sink or a source
            bool sink = isSink(name);
            bool source = isSource(name);

            // If it is a source, we may need to inspect what it points to
            if (source)
            {
                // arrowTo() returns all vertices this one points to
                var outgoingList = arrowTo(name);

                // If it only pointed to ONE vertex, then required becomes false
                if (outgoingList.Count == 1)
                {
                    Required = false;
                }
            }

            // Next remove all edges connected to the vertex

            Vertex<T> target = V[index];

            // Remove all incoming edges
            // Scan every vertex and remove edges pointing TO this one
            for (int i = 0; i < V.Count; i++)
            {
                V[i].E.RemoveAll(edge => edge.AdjVertex == target);
            }

            // Remove all outgoing edges FROM this vertex
            target.E.Clear();

            // SHIFT VERTEX LIST LEFT (remove the vertex itself)
            V.RemoveAt(index);

            // No NumCourse-- because adjacency list uses V.Count
        }

        // AddEdge
        // Adds the given edge (name1, name2) to the graph
        // Notes: Duplicate edges are not added
        //        By default, the cost of the edge is 0
        // Time complexity: O(n)

        public void AddEdge(T name1, T name2, int cost)
        {
            int i = FindCourse(name1);
            int j = FindCourse(name2);

            // Both vertices must exist
            if (i == -1 || j == -1)
            {
                return;
            }
            Vertex<T> start = V[i];
            Vertex<T> end = V[j];
            //add the edge with given cost
            foreach (var edge in start.E)
            {
                if (edge.AdjVertex == end)
                {
                    return;
                }
            }
            start.E.Add(new Edge<T>(end, cost));

            // Now juggle the global variables based on the relationship

            // Reset per-edge cases not edge-cases but the relation between the edges
            Required = false;
            Completed = false;
            Taking = false;
            Elective = false;
            CoRequisite = false;

            // Required prerequisite
            if (cost == 2)
            {
                Required = true;
                // This edge shows that if i take name2, name1 is required
                // We will most likely will use this later in the scheduler so part b
            }
            // Recommended prerequisite
            else if (cost == 1)
            {
                Elective = true;
            }
            // Co-requisite
            else if (cost == 0)
            {
                CoRequisite = true;
                // In our design, 3020 has an edge from and to 4050 would both use cost = 0 so they are co requisites
                // So we are adding call AddEdge twice for the bidirectional relation
            }

            // completed, taking, credit will be updated elsewhere
            // so when a course is marked completed, you might do:
            // completed = true; credit += 1;
        }

        // RemoveEdge
        // Removes the given edge (name1, name2) from the graph
        // Note: Nothing is done if the edge does not exist
        // Time complexity: O(n)

        public void RemoveEdge(T name1, T name2)
        {
            int i = FindCourse(name1);   // source
            int j = FindCourse(name2);   // destination

            // If either course doesn't exist, do nothing
            if (i == -1 || j == -1)
                return;

            Vertex<T> start = V[i];
            Vertex<T> end = V[j];

            // Remove all edges from start → end
            start.E.RemoveAll(edge => edge.AdjVertex == end);

            // ---------------------------------------------------------
            // DESIGN DOCUMENT LOGIC:
            // "if vertex n ONLY has an edge going to vertex m,
            //  and we remove that edge, mark required = false"
            // ---------------------------------------------------------

            bool hasOtherOutgoing = start.E.Count > 0;

            if (!hasOtherOutgoing)
                Required = false;

        }

        // Depth-First Search
        // Performs a depth-first search (with re-start)
        // Time complexity: O(max,(n,m))

        public void DepthFirstSearch()
        {
            int i;

            for (i = 0; i < V.Count; i++)     // Set all vertices as unvisited
                V[i].Visited = false;

            for (i = 0; i < V.Count; i++)
                if (!V[i].Visited)                  // (Re)start with vertex i
                {
                    DepthFirstSearch(V[i]);
                    Console.WriteLine();
                }
        }

        private void DepthFirstSearch(Vertex<T> v)
        {
            int j;
            Vertex<T> w;

            v.Visited = true;    // Output vertex when marked as visited
            Console.WriteLine(v.Name);

            for (j = 0; j < v.E.Count; j++)       // Visit next adjacent vertex
            {
                w = v.E[j].AdjVertex;  // Find index of adjacent vertex in V
                if (!w.Visited)
                    DepthFirstSearch(w);
            }
        }

        // Breadth-First Search
        // Performs a breadth-first search (with re-start)
        // Time Complexity: O(max(n,m))

        public void BreadthFirstSearch()
        {
            int i;

            for (i = 0; i < V.Count; i++)
                V[i].Visited = false;              // Set all vertices as unvisited

            for (i = 0; i < V.Count; i++)
                if (!V[i].Visited)                  // (Re)start with vertex i
                {
                    BreadthFirstSearch(V[i]);
                    Console.WriteLine();
                }
        }

        private void BreadthFirstSearch(Vertex<T> v)
        {
            int j;
            Vertex<T> w;
            Queue<Vertex<T>> Q = new Queue<Vertex<T>>();

            v.Visited = true;        // Mark vertex as visited when placed in the queue
            Q.Enqueue(v);            // Why? 

            while (Q.Count != 0)
            {
                v = Q.Dequeue();     // Output vertex when removed from the queue
                Console.WriteLine(v.Name);

                for (j = 0; j < v.E.Count; j++)    // Enqueue unvisited adjacent vertices
                {
                    w = v.E[j].AdjVertex;
                    if (!w.Visited)
                    {
                        w.Visited = true;          // Mark vertex as visited
                        Q.Enqueue(w);
                    }
                }
            }
        }

        // SetRequired
        // Sets the IsRequired flag for the given course
        // Note: Does nothing if the course does not exist
        public void SetRequired(T name, bool value)
        {
            int i = FindCourse(name);
            if (i > -1)
                V[i].IsRequired = value;
        }

        // CountRequiredCourses
        // Counts how many courses are marked as required
        // Time complexity: O(n)
        public int CountRequiredCourses()
        {
            int count = 0;

            for (int i = 0; i < V.Count; i++)
                if (V[i].IsRequired)
                    count++;

            return count;
        }
        // PrintVertices
        // Prints out all vertices of a graph
        // Time complexity: O(n)
        public void PrintVertices()
        {
            for (int i = 0; i < V.Count; i++)
                Console.WriteLine(V[i].Name);

            Console.ReadLine();
        }
        // PrintEdges
        // Prints out all edges of the graph
        // Time complexity: O(m)

        public void PrintEdges()
        {
            int i, j;
            for (i = 0; i < V.Count; i++)
                for (j = 0; j < V[i].E.Count; j++)
                    Console.WriteLine("(" + V[i].Name + "," + V[i].E[j].AdjVertex.Name + "," + V[i].E[j].Cost + ")");
            Console.ReadLine();
        }

        // isSink
        // Returns true if the given course has NO outgoing edges
        // Time complexity: O(1) for adjacency list
        private bool isSink(T name)
        {
            int index = FindCourse(name);
            if (index == -1)
                return false;

            // A sink has no outgoing edges
            return V[index].E.Count == 0;
        }

        // isSource
        // Returns true if the given course has NO incoming edges
        // Time complexity: O(m) since we must scan all edges
        private bool isSource(T name)
        {
            int index = FindCourse(name);
            if (index == -1)
                return false;

            Vertex<T> target = V[index];

            // Check every vertex's outgoing edges for an incoming edge
            for (int i = 0; i < V.Count; i++)
                for (int j = 0; j < V[i].E.Count; j++)
                    if (V[i].E[j].AdjVertex == target)
                        return false;   // Found an incoming edge

            return true; // No incoming edges found
        }

        // arrowTo
        // Returns a list of all courses that the given course points TO
        // Time complexity: O(k) where k is the number of outgoing edges
        private List<T> arrowTo(T name)
        {
            List<T> result = new List<T>();
            int index = FindCourse(name);

            if (index == -1)
                return result;

            // Add all adjacent vertices (outgoing edges)
            for (int j = 0; j < V[index].E.Count; j++)
                result.Add(V[index].E[j].AdjVertex.Name);

            return result;
        }

        private void updateCourse(T name)
        {
            // Placeholder for Task B logic
            // Will update required/completed/taking/credit based on scheduling
        }

    }

    // Test Class

    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Degree Graph Example (Adjacency List)\n");

            DirectedGraph<string> degree = new DirectedGraph<string>();

            // 1) Add some courses (vertices)
            string[] courses =
            {
        "COIS-1010", "COIS-1020", "COIS-2020",
        "COIS-2240", "COIS-3020", "COIS-3380",
        "COIS-4400"
    };

            foreach (var c in courses)
                degree.AddCourse(c);

            // 2) Mark some courses as required
            degree.SetRequired("COIS-2020", true);
            degree.SetRequired("COIS-3020", true);
            degree.SetRequired("COIS-3380", true);
            degree.SetRequired("COIS-4400", true);

            // 3) Add prerequisite edges (prereq -> course)
            // cost is just 0 for now (we're not using weights yet)
            degree.AddEdge("COIS-1010", "COIS-2020", 0);
            degree.AddEdge("COIS-1020", "COIS-2020", 0);

            degree.AddEdge("COIS-2020", "COIS-2240", 0);
            degree.AddEdge("COIS-2020", "COIS-3020", 0);

            degree.AddEdge("COIS-2240", "COIS-3380", 0);
            degree.AddEdge("COIS-3020", "COIS-3380", 0);

            degree.AddEdge("COIS-3380", "COIS-4400", 0);

            // 4) Print summary + edges
            int totalCreditsNeeded = 40;
            int requiredCourses = degree.CountRequiredCourses();

            Console.WriteLine("Total credits needed: " + totalCreditsNeeded);
            Console.WriteLine("Required courses: " + requiredCourses);
            Console.WriteLine("Electives allowed: " + Math.Max(0, totalCreditsNeeded - requiredCourses));
            Console.WriteLine();

            Console.WriteLine("Vertices:");
            degree.PrintVertices();   // NOTE: this currently pauses for Enter because of Console.ReadLine()

            Console.WriteLine("\nEdges (prereq -> course):");
            degree.PrintEdges();      // NOTE: also pauses for Enter

            Console.WriteLine("\nDFS Traversal (just to show connectivity):");
            degree.DepthFirstSearch();

            Console.WriteLine("\nBFS Traversal:");
            degree.BreadthFirstSearch();

            Console.ReadKey();
        }



    }
}