//
//  Assignment 2 - Ropes
//  Course COIS-3020H
//  names:Abdul-Wahab Imran, Aadit Chadda, 0784435, Drew Ragier,
//  
//  purpose:So in this assignment we will be reimplementing well making a implementation
//          of the rope data structures in this code file you weill see our implementations
//          Rope(string S) Void insert delete substring Find CharAt IndexOf Reverse Length ToString
//          PrintRope Node Build Concatenate split Rebalance   
//

using System.Collections;
using System.Diagnostics.Contracts;
using System.Drawing;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace Ropes
{
    public class Node
    {
        public string value;
        public Node left;
        public Node right;
        public int weight;
        public Node Parent;

        //default values for the implementation
        public Node(string value)
        {
            this.value = value;
            this.left = null;
            this.right = null;
            this.weight = 0;
            this.Parent = null;
            this.weight = weight;
        }

        //properties that the node itself will have
        public Node(Node left, Node right)
        {
            //assigning children
            this.left = left;
            this.right = right;
            //internal nodes have no value
            this.value = null;
            //weight is the total weight of the left subtree
            //a bit of 3430 here
            this.weight = (left == null ? 0 : left.weight);
            //parent pointers
            if (left != null) left.Parent = this;
            if (right != null) right.Parent = this;
            this.Parent = null;

        }
    }

    public class Rope
    {
        private Node root;     // Reference to the root of a BST
        public Rope(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                root = null;
                return;
            }
            root = Build(s, 0, s.Length - 1);
        }

        //methods that are done------------------------------------------------------------------
        // Deletes the characters from index i up to index j (exclusive).
        // This method follows the rope delete algorithm:
        // 1. Split at i eparates left part from the rest
        // 2. Split at j separates the middle (to delete) from the right part
        // 3. Discard the middle
        // 4. Join left + right
        // 5. Rebalance the rope

        public void Insert(string S, int i)
        {
            if (root == null)
            {
                root = Build(S, 0, S.Length);
                return;
            }
            if (i < 0) i = 0;
            if (i > Length()) i = Length();
            Node rightPart = split(root, i);
            Node leftPart = root;             // root was updated by Split

            Node insertNode = Build(S, 0, S.Length);

            Node temp = Concatenate(leftPart, insertNode);
            root = Concatenate(temp, rightPart);

            root = Rebalance(root);
        }

        public void Delete(int i, int j)
        {
            //initial check if the root is empty
            if (root == null)
            {
                Console.WriteLine("Cannot delete from an empty rope.");
                return;
            }

            if (i < 0 || j < i)
            {
                Console.WriteLine("Invalid delete range.");
                return;
            }

            //Split the rope at index i After this split leftPart = everything before i midright = everything from i onward
            Node leftPart = null;
            Node midright = null;

            SplitAtIndex(root, i, out leftPart, out midright);

            //split the second part at (j - i)
            // Because midright starts at original index i,
            // the deletion end index becomes (j - i) inside this subtree.
            Node middle = null;
            Node rightPart = null;

            SplitAtIndex(midright, j - i, out middle, out rightPart);

            //middle contains the characters to delete → discard it
            // (We simply do not reattach it.)

            //Join leftPart + rightPart
            root = Join(leftPart, rightPart);

            //Rebalance the rope after structural changes
            root = Rebalance(root);
        }

        public int Find(string s)
        {
            if (string.IsNullOrEmpty(s))
                return -1;

            return ToString().IndexOf(s);
        }

        public char CharAt(int index)
        {
            if (root == null)
                throw new Exception("Rope is empty.");

            // Stack for iterative inorder traversal
            Stack<Node> stack = new Stack<Node>();
            Node current = root;

            int remaining = index; // how many characters we still need to skip

            // Standard inorder traversal: left → Node → right
            while (stack.Count > 0 || current != null)
            {
                // Go left as far as possible
                while (current != null)
                {
                    stack.Push(current);
                    current = current.left;
                }

                // Visit the node
                current = stack.Pop();

                // If this is a leaf node, it contains actual characters
                if (current.left == null && current.right == null)
                {
                    string text = current.value;

                    // If the index falls inside this leaf, return the character
                    if (remaining < text.Length)
                    {
                        return text[remaining];
                    }

                    // Otherwise skip this leaf and continue
                    remaining -= text.Length;
                }

                // Move to the right subtree
                current = current.right;
            }

            throw new Exception("Index out of bounds.");
        }

        public void Reverse()
        {
            string current = ToString();

            // if (string.IsNullOrEmpty(current))
            // {
            //     root = null;
            //     return;
            // }

            // char[] chars = current.ToCharArray();
            // Array.Reverse(chars);
            // string reversed = new string(chars);

            // root = Build(reversed, 0, reversed.Length - 1);

            char[] chars = current.ToCharArray();
            string revWord = string.Empty;
            if (string.IsNullOrEmpty(current))
            {
                root = null;
                return;
            }
            for (int i = chars.Length - 1; i >= 0; i--)
            {
                revWord += chars[i];
            }
            Console.WriteLine(revWord);

        }

        public int Length()
        {
            // Local recursive function used to count characters in the rope.
            // This keeps everything inside ONE method, as required.
            int Count(Node node)
            {
                // Base case: empty subtree contributes 0 characters
                if (node == null)
                    return 0;

                // Leaf nodes contain the actual text stored in the rope.
                // Internal nodes contain no characters.
                if (node.left == null && node.right == null)
                {
                    // Return the number of characters stored in this leaf
                    return node.value.Length;
                }

                // Internal node: recursively count characters in both subtrees
                // and return the total.
                return Count(node.left) + Count(node.right);
            }

            // Start counting from the root of the rope
            return Count(root);
        }

        private void PrintRope(Node node, int indent)
        {
            if (node == null)
                return;

            PrintRope(node.right, indent + 8);

            Console.Write(new string(' ', indent));

            if (node.left == null && node.right == null)
                Console.WriteLine("\"" + node.value + "\" (" + node.weight + ")");
            else
                Console.WriteLine("[weight=" + node.weight + "]");

            PrintRope(node.left, indent + 8);
        }

        public void PrintRope()
        {
            PrintRope(root, 0);
        }
        private Node Concatenate(Node left, Node right)
        {
            Node result = Join(left, right);
            return Rebalance(result);
        }

        //since node p will be representing the leaf node where the split will be happening and int i will
        //represent the index inside the string where the split will happen.
        public Node split(Node p, int i)
        {

            // Perform the rope split using the split at index i honestly forget why i made that method
            //it was probally in one of my overthinking sessions it is to late for me to change and check so yes 
            //this is a was of space to have this method so what there really is a method 1 split that calls split at index
            //(dont ask overthought it but it works)
            SplitAtIndex(p, i, out Node left, out Node right);

            // Update the root to the left part
            root = left;

            // Return the right part to the caller
            return right;

        }

        private Node Rebalance(Node root)
        {
            // Safety check: empty tree is always balanced
            if (root == null)
                return null;

            // First check whether the rope is already balanced.
            // checkBalance() returns true if the depth difference
            // between left and right subtrees is <= 1.
            bool checkedBalance = checkBalance(root);

            // If the rope is already balanced, nothing to do.
            if (checkedBalance)
            {
                Console.WriteLine("The rope is already balanced");
                Console.WriteLine();
                return root;
            }

            // If we reach here, the rope is NOT balanced.
            // According to the design doc, we do NOT rebuild the entire tree
            // and we do NOT recursively rebalance subtrees.
            // Instead, we only look at the root and perform a single rotation
            // depending on which side is heavier.

            // Compute the depth of the left subtree
            int leftDepth = GetDepth(root.left);

            // Compute the depth of the right subtree
            int rightDepth = GetDepth(root.right);

            // CASE 1: left subtree is heavier than the right subtree.
            // The design doc says:
            // "If the left side of the tree is heavier than the right side
            // where the depth is > right_length + 1, we do a right rotation."
            if (leftDepth > rightDepth + 1)
            {
                // Perform a right rotation at the root
                root = Rotateright(root);
            }
            // CASE 2: right subtree is heavier than the left subtree.
            // The design doc says:
            // "If the right side of the tree is heavier than the left side
            // where the depth is > left_length + 1, we do a left rotation."
            else if (rightDepth > leftDepth + 1)
            {
                // Perform a left rotation at the root
                root = Rotateleft(root);
            }

            // Return the new root after rotation
            return root;
        }
        //now methods that need to finish
        public string Substring(int i, int j)
        {
            //checking if the rope is empty
            if (root == null)
            {
                Console.WriteLine("Cannot take substring from an empty rope.");
                return "";
            }

            //checking for invalid ranges
            if (i < 0 || j < i)
            {
                Console.WriteLine("Invalid substring range.");
                return "";
            }

            //first split at index i
            Node leftPart = null;
            Node midRight = null;
            SplitAtIndex(root, i, out leftPart, out midRight);

            //now split the second part at (j - i)
            Node middle = null;
            Node rightPart = null;
            SplitAtIndex(midRight, j - i, out middle, out rightPart);

            //middle now contains the substring as a rope
            //use your inorder traversal to collect the text
            StringBuilder sb = new StringBuilder();
            Inorder(middle, sb);

            return sb.ToString();
        }

        public int IndexOf(char c)
        {
            //if the rope is empty then nothing to search
            if (root == null)
                return -1;

            int index = 0;   //global character counter
            int result = -1; //stores the first match

            //use your inorder traversal to walk the rope in left-to-right order
            void Visit(Node node)
            {
                if (node == null || result != -1)
                    return;

                //go left first
                Visit(node.left);

                //if this is a leaf node then it contains actual text
                if (node.left == null && node.right == null && node.value != null)
                {
                    string text = node.value;

                    //scan each character in this leaf
                    for (int i = 0; i < text.Length; i++)
                    {
                        if (text[i] == c)
                        {
                            result = index; //found the first occurrence
                            return;
                        }
                        index++; //move to next global index
                    }
                }

                //go right
                Visit(node.right);
            }

            Visit(root);
            return result;
        }
        public string ToString()
        {
            // Use a StringBuilder for efficient concatenation
            StringBuilder sb = new StringBuilder();
            // Local recursive function for post-order traversal
            void Traverse(Node node)
            {
                if (node == null)
                    return;
                Traverse(node.left);
                Traverse(node.right);
                // Only leaf nodes contain text
                if (node.left == null && node.right == null && node.value != null)
                {
                    sb.Append(node.value);
                }
            }
            Traverse(root);
            return sb.ToString();
        }
        public Node Build(string s, int i, int j)
        {
            // Base case: empty range
            if (i >= j)
                return null;

            int length = j - i;

            // If substring fits in a leaf node (≤ 10 chars), create a leaf
            if (length <= 10)
            {
                string chunk = s.Substring(i, length);   // SAFE: length = j - i
                return new Node(chunk);
            }

            // Split in the middle
            int mid = i + length / 2;

            // Recursively build left and right subtrees
            Node left = Build(s, i, mid);
            Node right = Build(s, mid, j);

            // Create internal node
            Node parent = new Node(left, right);

            // Weight = total length of left subtree
            parent.weight = SubtreeLength(left);

            return parent;
        }
        //helper methods-------------------------------------------------------------

        // Checks whether the rope is balanced at the root.
        // This is NOT AVL balancing. We only check the depth difference
        // between the left and right subtrees. If the difference is <= 1,
        // the rope is considered balanced according to the design doc.
        //
        // This method does NOT perform rotations. It only reports whether
        // the tree is balanced. Rebalance() will decide what to do next.
        private bool checkBalance(Node root)
        {
            // An empty tree is always balanced
            if (root == null)
                return true;

            // Compute the depth of the left subtree
            int leftDepth = GetDepth(root.left);

            // Compute the depth of the right subtree
            int rightDepth = GetDepth(root.right);

            // Compute the absolute difference
            int diff = Math.Abs(leftDepth - rightDepth);

            // According to the design doc:
            // If the difference is more than 1, the rope is unbalanced.
            // Otherwise, it is balanced.
            return diff <= 1;
        }

        public int Size(Node node)
        {
            if (node == null)
                return 0;
            else
                return 1 + Size(node.left) + Size(node.right);
        }
        // inoder traversal to walk the tree well more easier to see the values from left to right
        //need to explain properly 
        public void Inorder(Node p, StringBuilder sb)
        {
            if (p == null) return;
            Inorder(p.left, sb);
            if (p.left == null && p.right == null && p.value != null)
                sb.Append(p.value);
            Inorder(p.right, sb);
        }

        // Computes the depth of a subtree.
        // Depth is defined as the longest path from this node to a leaf.
        // Used for soft balancing (Fibonacci-like) rather than strict AVL height.
        private int GetDepth(Node node)
        {
            if (node == null)
                return 0;

            // Depth = 1 + max depth of children
            return 1 + Math.Max(GetDepth(node.left), GetDepth(node.right));
        }

        // Performs a right rotation around the given root.
        // This is used when the left subtree is too heavy.
        private Node Rotateright(Node root)
        {
            // The new root becomes the left child
            Node newRoot = root.left;

            // If no left child, rotation cannot be performed
            if (newRoot == null)
                return root;

            // Move the right subtree of newRoot into root.left
            root.left = newRoot.right;

            // Make the old root the right child of newRoot
            newRoot.right = root;

            // Return the new root of this subtree
            return newRoot;
        }

        // Performs a left rotation around the given root.
        // This is used when the right subtree is too heavy.
        private Node Rotateleft(Node root)
        {
            // The new root becomes the right child
            Node newRoot = root.right;

            // If no right child, rotation cannot be performed
            if (newRoot == null)
                return root;

            // Move the left subtree of newRoot into root.right
            root.right = newRoot.left;

            // Make the old root the left child of newRoot
            newRoot.left = root;

            // Return the new root of this subtree
            return newRoot;
        }

        private int SubtreeLength(Node node)
        {
            if (node == null)
                return 0;

            if (node.left == null && node.right == null)
                return node.value.Length;

            return SubtreeLength(node.left) + SubtreeLength(node.right);
        }

        private void SplitAtIndex(Node node, int index, out Node left, out Node right)
        {
            // If null, both sides are empty
            if (node == null)
            {
                left = null;
                right = null;
                return;
            }

            // If leaf node, split its string directly
            if (node.left == null && node.right == null)
            {
                string text = node.value;

                // If index is inside this leaf, split the string
                if (index < text.Length)
                {
                    left = new Node(text.Substring(0, index));
                    right = new Node(text.Substring(index));
                }
                else
                {
                    // Entire leaf goes to left side
                    left = new Node(text);
                    right = null;
                }
                return;
            }

            // Internal node: use weight logic
            int leftLength = SubtreeLength(node.left);

            if (index < leftLength)
            {
                // Split inside the left subtree
                SplitAtIndex(node.left, index, out left, out Node newright);

                // Reattach newright with the original right subtree
                right = Join(newright, node.right);
            }
            else
            {
                // Split inside the right subtree
                SplitAtIndex(node.right, index - leftLength, out Node newleft, out right);

                // Reattach original left subtree with newleft
                left = Join(node.left, newleft);
            }

        }
        private Node Join(Node left, Node right)
        {
            // If one side is null, return the other
            if (left == null) return right;
            if (right == null) return left;

            // Create a new internal node
            Node parent = new Node(null);
            parent.left = left;
            parent.right = right;

            // weight = total length of left subtree
            parent.weight = SubtreeLength(left);

            return parent;
        }

        private void optimize()
        {
            //so for optimization what i will traverse the tree to find the 2 leaf nodes
            //and check to see if the sum of them both in terms of length is less than or equal to 
            //10 if true combine and move onto the next for all leaf nodes or until the inorder traversal is done
            //once done possibly return the value or print the tree.
            if (root == null)
                return;

            List<string> leaves = new List<string>();
            Leaves(root, leaves);

            List<string> merged = new List<string>();

            int i = 0;
            while (i < leaves.Count)
            {
                string current = leaves[i];
                i++;

                // Try merging with next leaf
                while (i < leaves.Count &&
                       current.Length + leaves[i].Length <= 10)
                {
                    current += leaves[i];
                    i++;
                }

                merged.Add(current);
            }

            string combined = string.Join("", merged);
            root = Build(combined, 0, combined.Length);
        }

        private void Leaves(Node p, List<string> leaves)
        {
            if (p == null) return;

            Leaves(p.left, leaves);

            if (p.left == null && p.right == null && p.value != null)
                leaves.Add(p.value);

            Leaves(p.right, leaves);

        }

        static void Main(string[] args)
        {
            int i, j;
            string usrInput = "";
            char choice;
            Rope rope = new Rope(usrInput);

            //menu loop
            while (true)
            {
                Console.WriteLine("hello user welcome to second assignment \n\n hopefully this one will be good \n\n Choose from the options Q to exit: \n\n- Insert(1)\n- Delete(2)\n-Substring(3)\n-Find(4)\n-at index(5)\n-Indexof(6)\n-Reverse(7)\n-Length(8)\n-ToString(9)\n-PrintRope(0)\n");
                choice = Convert.ToChar(Console.ReadLine());
                //exit condition
                if (choice == 'q' || choice == 'Q')
                    break;

                switch (choice)
                {
                    case '1':
                        Console.WriteLine("please enter the string you want:");
                        usrInput = Console.ReadLine();
                        Console.WriteLine("please enter the index where you want to insert it:");
                        i = Convert.ToInt32(Console.ReadLine());
                        rope.Insert(usrInput, i);

                        Console.WriteLine("would you like to optimize y/n: ");
                        choice = Convert.ToChar(Console.ReadLine());
                        if (choice == 'y' || choice == 'Y')
                        {
                            rope.optimize();
                        }
                        break;

                    case '2':
                        Console.WriteLine("enter start index:");
                        i = Convert.ToInt32(Console.ReadLine());
                        Console.WriteLine("enter end index:");
                        j = Convert.ToInt32(Console.ReadLine());
                        rope.Delete(i, j);
                        Console.WriteLine("deleted here is the world: \n", rope.ToString());

                        Console.WriteLine("woulDd you like to optimize y/n: ");
                        choice = Convert.ToChar(Console.ReadLine());
                        if (choice == 'y' || choice == 'Y')
                        {
                            rope.optimize();
                        }
                        break;

                    case '3':
                        Console.WriteLine("enter start index:");
                        i = Convert.ToInt32(Console.ReadLine());
                        Console.WriteLine("enter end index:");
                        j = Convert.ToInt32(Console.ReadLine());
                        Console.WriteLine("Substring: " + rope.Substring(i, j));
                        break;

                    case '4':
                        Console.WriteLine("enter string to find:");
                        usrInput = Console.ReadLine();
                        Console.WriteLine("Found at index: " + rope.Find(usrInput));
                        break;

                    case '5':
                        Console.WriteLine("enter index:");
                        i = Convert.ToInt32(Console.ReadLine());
                        Console.WriteLine("Character: " + rope.CharAt(i));
                        break;

                    case '6':
                        Console.WriteLine("enter character:");
                        char c = Console.ReadLine()[0];
                        Console.WriteLine("IndexOf: " + rope.IndexOf(c));
                        break;

                    case '7':
                        rope.Reverse();
                        Console.WriteLine("Rope reversed.");
                        break;

                    case '8':
                        Console.WriteLine("Length: " + rope.Length());
                        break;

                    case '9':
                        Console.WriteLine("Rope string: " + rope.ToString());
                        break;

                    case '0':
                        rope.PrintRope();
                        break;

                    default:
                        Console.WriteLine("Invalid choice.");
                        break;
                }
            }
        }
    }
}