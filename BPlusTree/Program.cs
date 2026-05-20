using System;
using System.Collections.Generic;

//------------------------------------------------------------------------
//
// Assignment 3 - B+-trees
// Course COIS-3020H
// names: Abdul-Wahab Imran, Aadit Chadda
//        Drew Ragier
//
// purpose: Defines the main node structures and core operations
// for a generic B+ Tree.
//
//------------------------------------------------------------------------

//------------------------------------------------------------------------
// name: BPlusNode
// purpose: Base class for all nodes in the B+ tree.
// It stores the list of keys and whether the node is a leaf or not.
//------------------------------------------------------------------------
public abstract class BPlusNode<KType, RType> where KType : IComparable<KType> {
    public bool IsLeaf;        
    public List<KType> Keys;    

    protected BPlusNode(bool isLeaf)
    {
        IsLeaf = isLeaf;
        Keys = new List<KType>();
    }
}

//------------------------------------------------------------------------
// name: LeafNode
// purpose: Represents a leaf node.
// Leaf nodes store the actual records and point to the next leaf,
// which helps with range queries.
//------------------------------------------------------------------------
public class LeafNode<KType, RType> : BPlusNode<KType, RType> where KType : IComparable<KType>{
    public List<RType> Records;             
    public LeafNode<KType, RType> Next;     

    public LeafNode() : base(true)
    {
        Records = new List<RType>();
        Next = null;
    }
}

//------------------------------------------------------------------------
// name: Record
// purpose: Simple test record with a key and value.
// This is the record type stored in the B+ tree for this program.
//------------------------------------------------------------------------
public class Record{
    public int Key { get; set; }
    public string Value { get; set; }

    public Record(int key, string value)
    {
        Key = key;
        Value = value;
    }

    public override string ToString()
    {
        return $"({Key}, {Value})";
    }
}

//------------------------------------------------------------------------
// name: InternalNode
// purpose: Represents an internal node.
// Internal nodes do not store actual records, only keys and child pointers
// to help guide the search down the tree.
//------------------------------------------------------------------------
public class InternalNode<KType, RType> : BPlusNode<KType, RType> where KType : IComparable<KType>{
    public List<BPlusNode<KType, RType>> Children;

    public InternalNode() : base(false)
    {
        Children = new List<BPlusNode<KType, RType>>();
    }
}

//------------------------------------------------------------------------
// name: BPlusTree
// purpose: Main B+ tree class.
// Supports insertion, searching, range queries, bulk insert,
// deletion, and merging another tree.
//------------------------------------------------------------------------
public class BPlusTree<KType, RType> where KType : IComparable<KType>{
    // minimum degree of the tree
    private int t; 

    // root node of the tree
    private BPlusNode<KType, RType> root;   

    //------------------------------------------------------------------------
    // Constructor
    // purpose: Create an empty B+ tree with one leaf node as the root.
    //------------------------------------------------------------------------
    public BPlusTree(int t){
        if (t < 2){
            throw new ArgumentException("t must be >= 2");
        }

        this.t = t;

        // start with one empty leaf node
        root = new LeafNode<KType, RType>();  
    }

    //------------------------------------------------------------------------
    // Constructor
    // purpose: Create a B+ tree and load it using a list of records.
    //------------------------------------------------------------------------
    public BPlusTree(int t, List<RType> L){
        if (t < 2){
            throw new ArgumentException("t must be >= 2");
        }

        this.t = t;
        root = new LeafNode<KType, RType>();

        // if the list has values, build the tree from them
        if (L != null && L.Count > 0){
            BulkInsert(L);
        }
    }

    //------------------------------------------------------------------------
    // name: Insert
    // purpose: Insert one record into the tree.
    // If the root is full, it is split first so insertion can continue.
    //------------------------------------------------------------------------
    public void Insert(RType r){
        // get the key from the record using reflection
        KType key = (KType)r.GetType().GetProperty("Key").GetValue(r);

        // if root is full, split it and create a new root above it
        if (root.Keys.Count == 2 * t - 1){
            var newRoot = new InternalNode<KType, RType>();
            newRoot.Children.Add(root);

            // split the old root before continuing
            SplitChild(newRoot, 0, root);   
            root = newRoot;
        }

        // insert into a node that is guaranteed not to be full
        InsertNonFull(root, key, r);
    }

    //------------------------------------------------------------------------
    // name: InsertNonFull
    // purpose: Insert into a node that is not full.
    // If the node is internal, keep going down until the correct leaf is found.
    //------------------------------------------------------------------------
    private void InsertNonFull(BPlusNode<KType, RType> node, KType key, RType record){
        // if we are at a leaf, insert the key/record in sorted order
        if (node.IsLeaf){
            var leaf = (LeafNode<KType, RType>)node;

            int pos = leaf.Keys.BinarySearch(key);

            // duplicate keys are not allowed
            if (pos >= 0){
                throw new Exception("Duplicate key");
            }

            // BinarySearch returns a negative value if not found,
            // so ~pos gives the correct insertion point
            pos = ~pos;

            leaf.Keys.Insert(pos, key);
            leaf.Records.Insert(pos, record);
            return;
        }

        // otherwise this is an internal node, so find the correct child
        var internalNode = (InternalNode<KType, RType>)node;

        int idx = internalNode.Keys.BinarySearch(key);
        idx = idx >= 0 ? idx + 1 : ~idx;

        var child = internalNode.Children[idx];

        // if the child is full, split it before going down
        if (child.Keys.Count == 2 * t - 1){
            SplitChild(internalNode, idx, child);

            // after split, decide whether to go left or right
            if (key.CompareTo(internalNode.Keys[idx]) > 0){
                idx++;
            }
        }

        InsertNonFull(internalNode.Children[idx], key, record);
    }

    //------------------------------------------------------------------------
    // name: SplitChild
    // purpose: Split a full child into two nodes and promote a key to the parent.
    // This is one of the main balancing steps in a B+ tree.
    //------------------------------------------------------------------------
    private void SplitChild(InternalNode<KType, RType> parent, int index, BPlusNode<KType, RType> child){
        int mid = t;

        // case 1: splitting a leaf node
        if (child.IsLeaf){
            var oldLeaf = (LeafNode<KType, RType>)child;
            var newLeaf = new LeafNode<KType, RType>();

            // move the second half of keys/records into the new leaf
            newLeaf.Keys.AddRange(oldLeaf.Keys.GetRange(mid, oldLeaf.Keys.Count - mid));
            newLeaf.Records.AddRange(oldLeaf.Records.GetRange(mid, oldLeaf.Records.Count - mid));

            // remove the moved values from the old leaf
            oldLeaf.Keys.RemoveRange(mid, oldLeaf.Keys.Count - mid);
            oldLeaf.Records.RemoveRange(mid, oldLeaf.Records.Count - mid);

            // update the linked list of leaves
            newLeaf.Next = oldLeaf.Next;
            oldLeaf.Next = newLeaf;

            // insert the first key of the new leaf into the parent
            parent.Keys.Insert(index, newLeaf.Keys[0]);
            parent.Children.Insert(index + 1, newLeaf);
        }
        else{
            // case 2: splitting an internal node
            var oldInternal = (InternalNode<KType, RType>)child;
            var newInternal = new InternalNode<KType, RType>();

            // promote the middle key to the parent
            parent.Keys.Insert(index, oldInternal.Keys[mid]);
            parent.Children.Insert(index + 1, newInternal);

            // move keys after the promoted key into the new internal node
            newInternal.Keys.AddRange(oldInternal.Keys.GetRange(mid + 1, oldInternal.Keys.Count - (mid + 1)));
            oldInternal.Keys.RemoveRange(mid, oldInternal.Keys.Count - mid);

            // move the matching children to the new internal node
            newInternal.Children.AddRange(oldInternal.Children.GetRange(mid + 1, oldInternal.Children.Count - (mid + 1)));
            oldInternal.Children.RemoveRange(mid + 1, oldInternal.Children.Count - (mid + 1));
        }
    }

    //------------------------------------------------------------------------
    // name: Search
    // purpose: Search for a key in the tree.
    // If found, return true and place the matching record into r.
    //------------------------------------------------------------------------
    public bool Search(KType k, ref RType r){
        BPlusNode<KType, RType> node = root;

        // move down through internal nodes until a leaf is reached
        while (!node.IsLeaf){
            var internalNode = (InternalNode<KType, RType>)node;

            int idx = internalNode.Keys.BinarySearch(k);
            idx = idx >= 0 ? idx + 1 : ~idx;

            node = internalNode.Children[idx];
        }

        // once at the leaf, do a direct search
        var leaf = (LeafNode<KType, RType>)node;

        int pos = leaf.Keys.BinarySearch(k);
        if (pos >= 0){
            r = leaf.Records[pos];
            return true;
        }

        return false;
    }

    //------------------------------------------------------------------------
    // name: Range
    // purpose: Return all records with keys between k1 and k2 inclusive.
    // This works well in a B+ tree because the leaves are linked together.
    //------------------------------------------------------------------------
    public List<RType> Range(KType k1, KType k2){
        List<RType> result = new List<RType>();

        BPlusNode<KType, RType> node = root;

        // first find the leaf where k1 would start
        while (!node.IsLeaf){
            var internalNode = (InternalNode<KType, RType>)node;

            int idx = internalNode.Keys.BinarySearch(k1);
            idx = idx >= 0 ? idx + 1 : ~idx;

            node = internalNode.Children[idx];
        }

        var leaf = (LeafNode<KType, RType>)node;

        // then move through linked leaves until we pass k2
        while (leaf != null){
            for (int i = 0; i < leaf.Keys.Count; i++){
                if (leaf.Keys[i].CompareTo(k1) >= 0 && leaf.Keys[i].CompareTo(k2) <= 0){
                    result.Add(leaf.Records[i]);
                }
                else if (leaf.Keys[i].CompareTo(k2) > 0){
                    // stop early once keys are larger than the range
                    return result;
                }
            }

            leaf = leaf.Next;
        }

        return result;
    }

    //------------------------------------------------------------------------
    // name: BulkInsert
    // purpose: Build the B+ tree from a list of records.
    // This creates the leaf level first, then builds internal levels upward.
    //------------------------------------------------------------------------
    public void BulkInsert(List<RType> L){
        if (L == null || L.Count == 0){
            return;
        }

        // sort records by key first so leaves can be built in order
        L.Sort((a, b) => {
            var ka = (KType)a.GetType().GetProperty("Key").GetValue(a);
            var kb = (KType)b.GetType().GetProperty("Key").GetValue(b);
            return ka.CompareTo(kb);
        });

        int maxKeys = 2 * t - 1;

        // build the leaf level first
        List<LeafNode<KType, RType>> leaves = new List<LeafNode<KType, RType>>();
        LeafNode<KType, RType> current = new LeafNode<KType, RType>();
        leaves.Add(current);

        foreach (var record in L){
            var key = (KType)record.GetType().GetProperty("Key").GetValue(record);

            // if current leaf is full, start a new one
            if (current.Keys.Count == maxKeys){
                var newLeaf = new LeafNode<KType, RType>();
                current.Next = newLeaf;
                current = newLeaf;
                leaves.Add(current);
            }

            current.Keys.Add(key);
            current.Records.Add(record);
        }

        // now build internal levels from the leaves upward
        List<BPlusNode<KType, RType>> level = new List<BPlusNode<KType, RType>>(leaves);

        while (level.Count > 1){
            List<BPlusNode<KType, RType>> next = new List<BPlusNode<KType, RType>>();

            // group children together under new internal nodes
            for (int i = 0; i < level.Count; i += (2 * t)){
                var internalNode = new InternalNode<KType, RType>();

                int end = Math.Min(i + 2 * t, level.Count);

                for (int j = i; j < end; j++)
                {
                    internalNode.Children.Add(level[j]);

                    // first key of each child after the first becomes a separator
                    if (j > i)
                        internalNode.Keys.Add(level[j].Keys[0]);
                }

                next.Add(internalNode);
            }

            level = next;
        }

        // the last remaining node becomes the root
        root = level[0];
    }

    //------------------------------------------------------------------------
    // name: Delete
    // purpose: Delete a key from the tree.
    // After deletion, shrink the root if needed.
    //------------------------------------------------------------------------
    public bool Delete(KType k){
        bool removed = DeleteInternal(root, k);

        // if the root is an internal node and becomes empty,
        // move the root down one level
        if (!root.IsLeaf && root.Keys.Count == 0){
            var internalRoot = (InternalNode<KType, RType>)root;
            root = internalRoot.Children[0];
        }

        return removed;
    }

    //------------------------------------------------------------------------
    // name: DeleteInternal
    // purpose: Recursive helper for deletion.
    // Goes down to the correct node and removes the key if found.
    //------------------------------------------------------------------------
    private bool DeleteInternal(BPlusNode<KType, RType> node, KType k){
        if (node.IsLeaf){
            var leaf = (LeafNode<KType, RType>)node;

            int pos = leaf.Keys.BinarySearch(k);
            if (pos < 0)
                return false;

            // remove key and matching record from the leaf
            leaf.Keys.RemoveAt(pos);
            leaf.Records.RemoveAt(pos);
            return true;
        }

        var internalNode = (InternalNode<KType, RType>)node;

        int idx = internalNode.Keys.BinarySearch(k);
        idx = idx >= 0 ? idx + 1 : ~idx;

        // make sure the child has enough space before going down
        EnsureChildHasSpace(internalNode, idx);

        return DeleteInternal(internalNode.Children[idx], k);
    }

    //------------------------------------------------------------------------
    // name: EnsureChildHasSpace
    // purpose: Before deleting from a child, make sure it has enough keys.
    // It may borrow from a sibling or merge with one if needed.
    //------------------------------------------------------------------------
    private void EnsureChildHasSpace(InternalNode<KType, RType> parent, int idx){
        var child = parent.Children[idx];

        // if child already has enough keys, nothing needs to be done
        if (child.Keys.Count >= t)
            return;

        // try borrowing from the left sibling first
        if (idx > 0 && parent.Children[idx - 1].Keys.Count >= t){
            BorrowFromLeft(parent, idx);
            return;
        }

        // otherwise try borrowing from the right sibling
        if (idx < parent.Children.Count - 1 && parent.Children[idx + 1].Keys.Count >= t){
            BorrowFromRight(parent, idx);
            return;
        }

        // if borrowing is not possible, merge with a sibling
        if (idx > 0){
            MergeChildren(parent, idx - 1);
        }
        else{
            MergeChildren(parent, idx);
        }
    }

    //------------------------------------------------------------------------
    // name: BorrowFromLeft
    // purpose: Move one key from the left sibling into the current child.
    // This helps avoid underflow during deletion.
    //------------------------------------------------------------------------
    private void BorrowFromLeft(InternalNode<KType, RType> parent, int idx){
        var child = parent.Children[idx];
        var left = parent.Children[idx - 1];

        if (child.IsLeaf){
            var leaf = (LeafNode<KType, RType>)child;
            var leftLeaf = (LeafNode<KType, RType>)left;

            // move last key/record from left leaf into front of current leaf
            leaf.Keys.Insert(0, leftLeaf.Keys[^1]);
            leaf.Records.Insert(0, leftLeaf.Records[^1]);

            leftLeaf.Keys.RemoveAt(leftLeaf.Keys.Count - 1);
            leftLeaf.Records.RemoveAt(leftLeaf.Records.Count - 1);

            // update parent separator key
            parent.Keys[idx - 1] = leaf.Keys[0];
        }
        else{
            var internalChild = (InternalNode<KType, RType>)child;
            var internalLeft = (InternalNode<KType, RType>)left;

            // move separator key from parent down into child
            internalChild.Keys.Insert(0, parent.Keys[idx - 1]);

            // move last key from left sibling up to parent
            parent.Keys[idx - 1] = internalLeft.Keys[^1];
            internalLeft.Keys.RemoveAt(internalLeft.Keys.Count - 1);

            // move last child pointer from left sibling to front of current child
            internalChild.Children.Insert(0, internalLeft.Children[^1]);
            internalLeft.Children.RemoveAt(internalLeft.Children.Count - 1);
        }
    }

    //------------------------------------------------------------------------
    // name: BorrowFromRight
    // purpose: Move one key from the right sibling into the current child.
    //------------------------------------------------------------------------
    private void BorrowFromRight(InternalNode<KType, RType> parent, int idx){
        var child = parent.Children[idx];
        var right = parent.Children[idx + 1];

        if (child.IsLeaf){
            var leaf = (LeafNode<KType, RType>)child;
            var rightLeaf = (LeafNode<KType, RType>)right;

            // move first key/record from right leaf into end of current leaf
            leaf.Keys.Add(rightLeaf.Keys[0]);
            leaf.Records.Add(rightLeaf.Records[0]);

            rightLeaf.Keys.RemoveAt(0);
            rightLeaf.Records.RemoveAt(0);

            // update parent separator key
            parent.Keys[idx] = rightLeaf.Keys[0];
        }
        else{
            var internalChild = (InternalNode<KType, RType>)child;
            var internalRight = (InternalNode<KType, RType>)right;

            // move parent separator down into child
            internalChild.Keys.Add(parent.Keys[idx]);

            // move first key from right sibling up to parent
            parent.Keys[idx] = internalRight.Keys[0];
            internalRight.Keys.RemoveAt(0);

            // move first child pointer from right sibling to current child
            internalChild.Children.Add(internalRight.Children[0]);
            internalRight.Children.RemoveAt(0);
        }
    }

    //------------------------------------------------------------------------
    // name: MergeChildren
    // purpose: Combine two neighboring children into one node.
    // This is used when neither sibling can lend a key.
    //------------------------------------------------------------------------
    private void MergeChildren(InternalNode<KType, RType> parent, int idx){
        var left = parent.Children[idx];
        var right = parent.Children[idx + 1];

        if (left.IsLeaf){
            var L = (LeafNode<KType, RType>)left;
            var R = (LeafNode<KType, RType>)right;

            // combine all keys and records into the left leaf
            L.Keys.AddRange(R.Keys);
            L.Records.AddRange(R.Records);

            // keep the linked leaf chain connected
            L.Next = R.Next;
        }
        else{
            var L = (InternalNode<KType, RType>)left;
            var R = (InternalNode<KType, RType>)right;

            // bring the parent separator down, then append right side data
            L.Keys.Add(parent.Keys[idx]);
            L.Keys.AddRange(R.Keys);
            L.Children.AddRange(R.Children);
        }

        // remove the separator key and the right child from the parent
        parent.Keys.RemoveAt(idx);
        parent.Children.RemoveAt(idx + 1);
    }

    //------------------------------------------------------------------------
    // name: Merge
    // purpose: Merge another B+ tree into this one by inserting all of its
    // records into the current tree.
    //------------------------------------------------------------------------
    public void Merge(BPlusTree<KType, RType> B){
        // start at the leftmost leaf of tree B
        BPlusNode<KType, RType> node = B.root;
        while (!node.IsLeaf){
            node = ((InternalNode<KType, RType>)node).Children[0];
        }

        var leaf = (LeafNode<KType, RType>)node;

        // walk through all leaves in B and insert records into this tree
        while (leaf != null){
            for (int i = 0; i < leaf.Keys.Count; i++){
                KType key = leaf.Keys[i];
                RType record = leaf.Records[i];

                // do not allow duplicates during merge
                RType temp = default;
                if (Search(key, ref temp))
                    throw new Exception("Duplicate key during merge.");

                Insert(record);
            }

            leaf = leaf.Next;
        }
    }
}

class Program {
    //------------------------------------------------------------------------
    // name: Main
    // purpose: This is the main driver program.
    // It lets the user interact with the B+ tree by choosing operations
    // from a menu.
    //------------------------------------------------------------------------
    public static void Main(){
        Console.WriteLine("=== B+ Tree Interactive Program ===");

        Console.Write("Enter minimum degree t: ");
        int t = int.Parse(Console.ReadLine());

        // create the main tree
        BPlusTree<int, Record> tree = new BPlusTree<int, Record>(t);

        while(true){
            Console.WriteLine("\nChoose an operation: \n\n1. Insert \n2. Delete \n3. Search \n4. Range Query \n5. Bulk Insert \n6. Merge Another Tree \n7. Exit \n\nEnter choice: ");
            string choice = Console.ReadLine();
            Console.WriteLine();

            switch (choice){
                // option 1: insert one record into the tree
                case "1": 
                    Console.Write("Enter key to insert: ");
                    int key = int.Parse(Console.ReadLine());

                    Console.Write("Enter value: ");
                    string val = Console.ReadLine();

                    try{
                        tree.Insert(new Record(key, val));
                        Console.WriteLine("Inserted successfully.");
                    }
                    catch (Exception ex){
                        Console.WriteLine("Insert failed: " + ex.Message);
                    }
                    break;
                
                // option 2: delete a record by key
                case "2":   
                    Console.Write("Enter key to delete: ");
                    int delKey = int.Parse(Console.ReadLine());

                    bool deleted = tree.Delete(delKey);
                    Console.WriteLine(deleted ? "Deleted successfully." : "Key not found.");
                    break;
                
                // option 3: search for one key
                case "3":   
                    Console.Write("Enter key to search: ");
                    int searchKey = int.Parse(Console.ReadLine());

                    Record found = null;
                    if (tree.Search(searchKey, ref found)){
                        Console.WriteLine("Found: " + found);
                    }
                    else{
                        Console.WriteLine("Key not found.");
                    }
                    break;

                // option 4: display all records in a key range
                case "4":   
                    Console.Write("Enter k1: ");
                    int k1 = int.Parse(Console.ReadLine());

                    Console.Write("Enter k2: ");
                    int k2 = int.Parse(Console.ReadLine());

                    var results = tree.Range(k1, k2);

                    Console.WriteLine($"Records in range [{k1}, {k2}]:");
                    foreach (var r in results){
                        Console.WriteLine(r);
                    }
                    break;

                // option 5: insert many records at once
                case "5":   
                    Console.Write("How many records to bulk insert? ");
                    int count = int.Parse(Console.ReadLine());

                    List<Record> list = new List<Record>();

                    for (int i = 0; i < count; i++){
                        Console.Write($"Record {i + 1} key: ");
                        int bk = int.Parse(Console.ReadLine());

                        Console.Write("Value: ");
                        string bv = Console.ReadLine();

                        list.Add(new Record(bk, bv));
                    }

                    try{
                        tree.BulkInsert(list);
                        Console.WriteLine("Bulk insert completed.");
                    }
                    catch (Exception ex){
                        Console.WriteLine("Bulk insert failed: " + ex.Message);
                    }
                    break;

                // option 6: create another tree and merge it into the current one
                case "6":   
                    Console.WriteLine("Creating second tree to merge...");
                    BPlusTree<int, Record> other = new BPlusTree<int, Record>(t);

                    Console.Write("How many records in second tree? ");
                    int m = int.Parse(Console.ReadLine());

                    for (int i = 0; i < m; i++){
                        Console.Write($"Record {i + 1} key: ");
                        int mk = int.Parse(Console.ReadLine());

                        Console.Write("Value: ");
                        string mv = Console.ReadLine();

                        other.Insert(new Record(mk, mv));
                    }

                    try{
                        tree.Merge(other);
                        Console.WriteLine("Trees merged successfully.");
                    }
                    catch (Exception ex){
                        Console.WriteLine("Merge failed: " + ex.Message);
                    }
                    break;

                // option 7: exit the program
                case "7":
                    Console.WriteLine("Exiting program.");
                    return;

                // if the user enters something invalid
                default:
                    Console.WriteLine("Invalid choice.");
                    break;
            }
        }
    }
}