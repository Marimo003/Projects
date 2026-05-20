#include <pthread.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <time.h>
#include <mpi.h>
#include <ctype.h>
#include <iostream>
#include <vector>
#include <fstream>
using namespace std;

//-------------------------------------------------------------------------------
// Class: Node
//
// Purpose:
//     Represents a single node in the Rope data structure. A node may be a
//     leaf containing a string fragment, or an internal node with left and
//     right children. Internal nodes store a weight equal to the total length
//     of the left subtree, which supports fast indexing and substring operations.
//-------------------------------------------------------------------------------

class Node
{
public:
    string value;
    Node* left;
    Node* right;
    int weight;
    Node* Parent;

    //default values for the implementation
    Node(string value)
    {
        this->value = value;
        this->left = NULL;
        this->right = NULL;
        this->weight = 0;
        this->Parent = NULL;
    }

    //properties that the node itself will have
    Node(Node* left, Node* right)
    {
        //assigning children
        this->left = left;
        this->right = right;
        //internal nodes have no value
        this->value = "";
        //weight is the total weight of the left subtree
        this->weight = (left == NULL ? 0:   left->weight);
        //parent pointers
        if (left != NULL) left->Parent = this;
        if (right != NULL) right->Parent = this;
        this->Parent = NULL;
    }
};

//-------------------------------------------------------------------------------
// Class: Rope
//
// Purpose:
//     Implements a Rope data structure for efficient string storage,
//     concatenation, splitting, and substring operations. The Rope is built
//     from Node objects and supports dictionary lookups, insertion, and
//     rebalancing. Used during decryption to quickly search for valid words.
//-------------------------------------------------------------------------------

class Rope
{
private:
    Node* root;
public:
    int Length() {
        return SubtreeLength(root);
    }

public:
    Rope() { root = NULL; }

    Rope(string s)
    {
        if (s.empty())
        {
            root = NULL;
            return;
        }
        root = Build(s, 0, s.length());
    }

    void setRoot(Node* r) { root = r; }
    Node* getRoot() { return root; }

    void Insert(string S, int i = -1)
    {
        if (root == NULL)
        {
            root = Build(S, 0, S.length());
            return;
        }
        if (i < 0) i = Length();
        if (i > Length()) i = Length();

        Node* rightPart = split(root, i);
        Node* leftPart = root; //root was updated by split

        Node* insertNode = Build(S, 0, S.length());

        Node* temp = Concatenate(leftPart, insertNode);
        root = Concatenate(temp, rightPart);

        root = Rebalance(root);
    }

    int Find(string s)
    {
        if (s.empty())
            return -1;

        return ToString().find(s);
    }

private:
    Node* Concatenate(Node* left, Node* right)
    {
        Node* result = Join(left, right);
        return Rebalance(result);
    }

public:
    Node* split(Node* p, int i)
    {
        Node* left;
        Node* right;
        SplitAtIndex(p, i, left, right);

        //Update root to the left part
        root = left;

        //Return right part
        return right;
    }

private:
    Node* Rebalance(Node* root)
    {
        if (root == NULL) return NULL;

        bool checkedBalance = checkBalance(root);

        if (checkedBalance)
        {
            //cout << "The rope is already balanced" << endl << endl;
            return root;
        }

        int leftDepth = GetDepth(root->left);
        int rightDepth = GetDepth(root->right);

        if (leftDepth > rightDepth + 1) root = Rotateright(root);
        else if (rightDepth > leftDepth + 1) root = Rotateleft(root);

        return root;
    }

public:
    string Substring(int i, int j)
    {
        if (root == NULL)
        {
            cout << "Cannot take substring from an empty rope." << endl;
            return "";
        }

        if (i < 0 || j < i)
        {
            cout << "Invalid substring range." << endl;
            return "";
        }

        Node* leftPart = NULL;
        Node* midRight = NULL;
        SplitAtIndex(root, i, leftPart, midRight);

        Node* middle = NULL;
        Node* rightPart = NULL;
        SplitAtIndex(midRight, j - i, middle, rightPart);

        string result = "";
        Inorder(middle, result);

        return result;
    }

private:
    void IndexHelper(Node* node, char c, int& index, int& result)
    {
        if (node == NULL || result != -1) return;

        IndexHelper(node->left, c, index, result);

        if (node->left == NULL && node->right == NULL && node->value != "")
        {
            string text = node->value;
            for (int i = 0; i < text.length(); i++)
            {
                if (text[i] == c) { result = index; return; }
                index++;
            }
        }

        IndexHelper(node->right, c, index, result);
    }

public:
    string ToString()
    {
        string result = "";
        Traverse(root, result);
        return result;
    }

private:
    void Traverse(Node* node, string& result)
    {
        if (node == NULL) return;

        Traverse(node->left, result);
        Traverse(node->right, result);

        if (node->left == NULL && node->right == NULL && node->value != "")
            result += node->value;
    }

public:
    Node* Build(string s, int i, int j)
    {
        if (i >= j) return NULL;

        int length = j - i;
        if (length <= 10) return new Node(s.substr(i, length));

        int mid = i + length / 2;
        Node* left = Build(s, i, mid);
        Node* right = Build(s, mid, j);

        Node* parent = new Node(left, right);
        parent->weight = SubtreeLength(left);

        return parent;
    }

private:
    bool checkBalance(Node* root)
    {
        if (root == NULL) return true;

        int leftDepth = GetDepth(root->left);
        int rightDepth = GetDepth(root->right);

        return abs(leftDepth - rightDepth) <= 1;
    }

public:
    int Size(Node* node)
    {
        if (node == NULL) return 0;
        return 1 + Size(node->left) + Size(node->right);
    }

    void Inorder(Node* p, string& result)
    {
        if (p == NULL) return;

        Inorder(p->left, result);
        if (p->left == NULL && p->right == NULL && p->value != "")
            result += p->value;
        Inorder(p->right, result);
    }

private:
    int GetDepth(Node* node)
    {
        if (node == NULL) return 0;
        return 1 + max(GetDepth(node->left), GetDepth(node->right));
    }

    Node* Rotateright(Node* root)
    {
        Node* newRoot = root->left;
        if (!newRoot) return root;
        root->left = newRoot->right;
        newRoot->right = root;
        return newRoot;
    }

    Node* Rotateleft(Node* root)
    {
        Node* newRoot = root->right;
        if (!newRoot) return root;
        root->right = newRoot->left;
        newRoot->left = root;
        return newRoot;
    }

    int SubtreeLength(Node* node)
    {
        if (!node) return 0;
        if (!node->left && !node->right) return node->value.length();
        return SubtreeLength(node->left) + SubtreeLength(node->right);
    }

    void SplitAtIndex(Node* node, int index, Node*& left, Node*& right)
    {
        if (!node) { left = right = NULL; return; }

        if (!node->left && !node->right)
        {
            string text = node->value;
            if (index < text.length())
            {
                left = new Node(text.substr(0, index));
                right = new Node(text.substr(index));
            }
            else { left = new Node(text); right = NULL; }
            return;
        }

        int leftLength = SubtreeLength(node->left);

        if (index < leftLength)
        {
            Node* newright;
            SplitAtIndex(node->left, index, left, newright);
            right = Join(newright, node->right);
        }
        else
        {
            Node* newleft;
            SplitAtIndex(node->right, index - leftLength, newleft, right);
            left = Join(node->left, newleft);
        }
    }

    Node* Join(Node* left, Node* right)
    {
        if (!left) return right;
        if (!right) return left;

        Node* parent = new Node(left, right);
        parent->weight = SubtreeLength(left);
        return parent;
    }
};

static inline Node* insert(Node* root, const char* word)
{
    Rope rope;
    rope.setRoot(root);
    rope.Insert(string(word));
    return rope.getRoot();
}


//-------------------------------------------------------------------------------

//thread structs
typedef struct {
    char *text;
    int start;
    int end;
    unsigned int shift;
} EncryptData;

typedef struct {
    char *text;
    int start;
    int end;
    int shift;
    int matches;
    Rope *dict;   //changed to Rope class
} DecryptData;

//helper functions (may not neet this)
static inline char shiftBack(char c, int shift) {
    if (!isalpha((unsigned char)c)) return c;
    char base = islower((unsigned char)c) ? 'a':   'A';
    return (char)((c - base - shift + 26) % 26 + base);
}

//build dictionary
Rope* buildDictionary() {
    //again for build dictionary call the insert function from the ropes.h file
    //save the results well tree in the correct variable type
    //return to main

    FILE *fp = fopen("words.txt", "r");
    if (!fp) {
        perror("Could not open words.txt");
        return NULL;
    }

    Rope *dict = new Rope(""); //create empty rope
    char buffer[256];

    while (fscanf(fp, "%255s", buffer) == 1) {
        dict->Insert(buffer, dict->ToString().length()); //append
    }

    fclose(fp);
    return dict;
}
//-------------------------------------------------------------------------------
// Function: encryptThread
//
// Purpose:
//     Thread routine used during encryption. Each thread processes a specific
//     chunk of the text buffer and applies the assigned Caesar shift to all
//     alphabetic characters within its range.
//
// Parameters:
//     arg - pointer to an EncryptData struct containing:
//             • text: output buffer to modify
//             • start: starting index for this thread
//             • end: ending index for this thread
//             • shift: Caesar shift value
//
// Output:
//     Returns NULL. All modifications are applied directly to the shared buffer.
//-------------------------------------------------------------------------------
void* encryptThread(void *arg) {
    EncryptData *data = (EncryptData*)arg;

    //each thread will go through its assigned chunk and shift all alphabetic characters
    for (int i = data->start; i < data->end; i++) {
        if (isalpha((unsigned char)data->text[i])) {
            char base = islower((unsigned char)data->text[i]) ? 'a':   'A';
            data->text[i] = (data->text[i] - base + data->shift) % 26 + base;
        }
    }

    return NULL;
}

//-------------------------------------------------------------------------------
// Function: encrypt
//
// Written by: Abdul-Wahab Imran 0757866
//
// Purpose:
//     This function performs parallel Caesar‑cipher encryption on the input
//     text using multiple pthreads. A single random shift value between 0–25
//     is generated at the start of the function, and every thread applies the
//     same shift to its assigned chunk of the text. Alphabetic characters are
//     rotated while punctuation, digits, and whitespace remain unchanged.
//
//     The input buffer is copied into a new output buffer so that encryption
//     does not modify the original text. Each thread updates its portion of
//     the output buffer in place, and the fully encrypted string is returned
//     to the caller once all threads have completed.
//
// Parameters:
//     input: pointer to the original plaintext buffer
//     numThreads: number of pthreads to use for parallel encryption
//
// Output:
//     Returns a newly allocated char* containing the encrypted text.
//     The caller is responsible for freeing this memory.
//
//-------------------------------------------------------------------------------
char* encrypt(char *input, int numThreads) {
    //for encryption we simply generate one random shift value
    //and apply it to the entire text using multiple threads
    //each thread handles a chunk of the text and applies the same shift
    //punctuation and spaces are left unchanged

    unsigned long len = strlen(input);
    char *output = (char*)malloc(len + 1);
    strcpy(output, input);

    //random shift between 0–25
    unsigned int shift = arc4random_uniform(26);

    //print the shift used so the user knows the rotation
    printf("Encryption shift used: %u\n", shift);

    pthread_t threads[numThreads];
    EncryptData tdata[numThreads];

    int chunk = len / numThreads;

    //create threads and assign each one a section of the text
    for (int i = 0; i < numThreads; i++) {
        tdata[i].text = output;
        tdata[i].start = i * chunk;
        tdata[i].end = (i == numThreads - 1) ? len:   (i + 1) * chunk;
        tdata[i].shift = shift;

        pthread_create(&threads[i], NULL, encryptThread, &tdata[i]);
    }

    //wait for all threads to finish
    for (int i = 0; i < numThreads; i++)
        pthread_join(threads[i], NULL);
    return output;
}

//-------------------------------------------------------------------------------
// Function: decryptThread
//
// Written by: Abdul-Wahab Imran 0757866
//
// Purpose:
//     This thread function is responsible for testing a single Caesar shift
//     on a specific chunk of the ciphertext. Each thread applies the assigned
//     shift to its portion of the text, extracts alphabetic sequences to form
//     candidate words, and checks those words against the rope-based dictionary.
//
//     Every successful dictionary match increases the thread’s local match
//     counter, which is later combined with other threads to evaluate how
//     effective the current shift is. This function does not return a value;
//     instead, it updates the shared DecryptData structure passed to it.
//
// Parameters:
//     arg - a pointer to a DecryptData struct containing:
//             • text: the ciphertext buffer
//             • start: starting index of this thread's chunk
//             • end: ending index of this thread's chunk
//             • shift: the Caesar shift being tested
//             • dict: pointer to the rope dictionary
//             • matches: thread-local match counter
//
// Output:
//     Returns NULL. All results are stored in the DecryptData struct.
//-------------------------------------------------------------------------------
void* decryptThread(void *arg) {
    DecryptData *data = (DecryptData*)arg;

    //temporary buffer to build each word
    char word[128];
    int wpos = 0;

    //go through the assigned chunk and apply the candidate shift
    for (int i = data->start; i < data->end; i++) {
        char c = shiftBack(data->text[i], data->shift);

        //build alphabetic words
        if (isalpha((unsigned char)c)) {
            if (wpos < 127)
                word[wpos++] = c;
        } else {
            //end of a word → check dictionary
            if (wpos > 0) {
                word[wpos] = '\0';
                if (data->dict->Find(word) != -1)
                    data->matches++;
                wpos = 0;
            }
        }
    }

    //check last word if chunk ends in a letter
    if (wpos > 0) {
        word[wpos] = '\0';
        if (data->dict->Find(word) != -1)
            data->matches++;
    }

    return NULL;
}

//-------------------------------------------------------------------------------
// Function: decrypt
//
// Written by: Abdul-Wahab Imran 0757866
//
// Purpose:
//     This function performs parallel decryption of a Caesar‑cipher encrypted
//     text using a hybrid MPI + pthreads approach. Each MPI rank is assigned
//     a subset of the 26 possible Caesar shifts, and within each rank multiple
//     threads test their assigned shift by scanning chunks of the ciphertext
//     and checking for valid dictionary words stored in a rope data structure.
//
//     The shift that produces the highest number of dictionary matches is
//     considered the correct rotation. MPI_Allreduce is then used to determine
//     the globally best shift across all ranks. Only rank 0 reconstructs the
//     fully decrypted plaintext using the winning shift and returns it.
//
// Parameters:
//     cipher: the encrypted input text buffer
//     dict: pointer to the rope dictionary used for word matching
//     numThreads: number of pthreads to use per MPI rank
//
// Output:
//     Returns a newly allocated char* containing the fully decrypted text
//     (only on rank 0). All other ranks return NULL.
//
//-------------------------------------------------------------------------------
char* decrypt(char *cipher, Rope *dict, int numThreads) {
    //decryption tries all 26 possible Caesar shifts
    //MPI divides the shifts among the ranks
    //each rank tests its assigned shifts using threads
    //each thread checks its chunk for dictionary word matches
    //the shift with the highest number of matches is assumed to be correct

    int rank, size;
    MPI_Comm_rank(MPI_COMM_WORLD, &rank);
    MPI_Comm_size(MPI_COMM_WORLD, &size);

    int len = strlen(cipher);

    //divide the 26 shifts among MPI ranks
    int shiftsPerRank = 26 / size;
    int startShift = rank * shiftsPerRank;
    int endShift = (rank == size - 1) ? 26:   startShift + shiftsPerRank;

    int bestShift = 0;
    int bestScore = -1;

    //test each shift assigned to this rank
    for (int shift = startShift; shift < endShift; shift++) {
        pthread_t threads[numThreads];
        DecryptData tdata[numThreads];

        int chunk = len / numThreads;

        //create threads to test this shift
        for (int i = 0; i < numThreads; i++) {
            tdata[i].text = cipher;
            tdata[i].start = i * chunk;
            tdata[i].end = (i == numThreads - 1) ? len:   (i + 1) * chunk;
            tdata[i].shift = shift;
            tdata[i].matches = 0;
            tdata[i].dict = dict;

            pthread_create(&threads[i], NULL, decryptThread, &tdata[i]);
        }

        //combine match counts from all threads
        int totalMatches = 0;
        for (int i = 0; i < numThreads; i++) {
            pthread_join(threads[i], NULL);
            totalMatches += tdata[i].matches;
        }

        //keep the best shift for this rank
        if (totalMatches > bestScore) {
            bestScore = totalMatches;
            bestShift = shift;
        }
    }

    //find the best shift across all ranks
    struct { int score; int shift; } local = { bestScore, bestShift }, global;

    MPI_Allreduce(&local, &global, 1, MPI_2INT, MPI_MAXLOC, MPI_COMM_WORLD);

    //print the winning shift
    if (rank == 0)
        printf("Decryption shift found: %d\n", global.shift);

    //only rank 0 reconstructs the final plaintext
    if (rank != 0)
        return NULL;

    char *output = (char*)malloc(len + 1);

    //apply the winning shift to the entire ciphertext
    for (int i = 0; i < len; i++)
        output[i] = shiftBack(cipher[i], global.shift);

    output[len] = '\0';
    return output;
}

//------------------------------------------------------------------------
//
// name: FinalCode.cpp
//
// Written by: Abdul-Wahab Imran 0757866
//
// Purpose:
//     This program performs parallel encryption and decryption of text
//     files using a hybrid MPI + pthreads approach. A rope data structure
//     is used to store and search dictionary words efficiently during the
//     decryption phase. Encryption applies a single random Caesar shift
//     across the entire input, while decryption tests all 26 possible
//     shifts in parallel across MPI ranks and threads.
//
//     The program measures the execution time of repeated runs for
//     benchmarking purposes, prints the total and average runtime, and
//     writes the final encrypted or decrypted output to a file.
//
// Parameters:
//     The command line must contain 5 parameters:
//
//         argv[1]: 'e' for encrypt or 'd' for decrypt
//         argv[2]: input file name
//         argv[3]:  output file name
//         argv[4]: number of pthreads to use
//         argv[5]: number of repetitions for timing
//
//     The number of MPI processes is controlled externally using mpirun.
//
// Output:
//     The program prints the shift used for encryption or the shift
//     discovered during decryption, displays the total and average
//     runtime across all repetitions, prints the final processed text
//     to the terminal, and writes the result to the specified output file.
//
//------------------------------------------------------------------------

int main(int argc, char *argv[]) {
    MPI_Init(&argc, &argv);

    int rank, size;
    MPI_Comm_rank(MPI_COMM_WORLD, &rank);
    MPI_Comm_size(MPI_COMM_WORLD, &size);

    //check for correct number of arguments
    if (argc < 6) {
        if (rank == 0)
            printf("Usage: %s [e|d] input.txt output.txt threads runs\n", argv[0]);
        MPI_Finalize();
        return 1;
    }

    char mode = argv[1][0];
    int numThreads = atoi(argv[4]);
    int runs = atoi(argv[5]);

    //create the rope dictionary
    Rope *dictionary = new Rope();

    string dictStr;
    int dictLen = 0;

    //only rank 0 loads words.txt, then broadcasts it to all ranks
    if (rank == 0) {
        ifstream file("words.txt");
        if (!file) {
            perror("words.txt");
            MPI_Abort(MPI_COMM_WORLD, 1);
        }

        string line;
        while (getline(file, line)) {
            dictStr += line + " ";
        }

        dictLen = dictStr.size();
    }

    //broadcast dictionary size and contents
    MPI_Bcast(&dictLen, 1, MPI_INT, 0, MPI_COMM_WORLD);

    char* dictBuffer = (char*)malloc(dictLen + 1);

    if (rank == 0)
        strcpy(dictBuffer, dictStr.c_str());

    MPI_Bcast(dictBuffer, dictLen + 1, MPI_CHAR, 0, MPI_COMM_WORLD);

    //build the rope dictionary on every rank
    dictionary->setRoot(dictionary->Build(string(dictBuffer), 0, dictLen));

    free(dictBuffer);

    char *buffer = NULL;
    int len = 0;

    //only rank 0 loads the input file, then broadcasts it
    if (rank == 0) {
        FILE *fp = fopen(argv[2], "r");
        if (!fp) {
            perror("Input file");
            MPI_Abort(MPI_COMM_WORLD, 1);
        }

        fseek(fp, 0, SEEK_END);
        long size = ftell(fp);
        rewind(fp);

        buffer = (char*)malloc(size + 1);
        fread(buffer, 1, size, fp);
        buffer[size] = '\0';
        fclose(fp);

        len = strlen(buffer);
    }

    //broadcast input size and content
    MPI_Bcast(&len, 1, MPI_INT, 0, MPI_COMM_WORLD);

    if (rank != 0)
        buffer = (char*)malloc(len + 1);

    MPI_Bcast(buffer, len + 1, MPI_CHAR, 0, MPI_COMM_WORLD);

    //timing variables
    double totalTime = 0.0;
    char *result = NULL;

    //run the encryption/decryption multiple times for timing
    for (int r = 0; r < runs; r++) {

        MPI_Barrier(MPI_COMM_WORLD);
        double start = MPI_Wtime();

        if (mode == 'e') {
            if (rank == 0)
                result = encrypt(buffer, numThreads);
        }
        else if (mode == 'd') {
            result = decrypt(buffer, dictionary, numThreads);
        }

        MPI_Barrier(MPI_COMM_WORLD);
        double end = MPI_Wtime();

        if (rank == 0)
            totalTime += (end - start);

        //free result after each timed run (only rank 0 allocates it)
        if (result && rank == 0)
            free(result);
    }

    //after timing, run one final time to produce the actual output file
    if (rank == 0) {
        result = (mode == 'e') ? encrypt(buffer, numThreads)
                            :    decrypt(buffer, dictionary, numThreads);

        FILE *out = fopen(argv[3], "w");
        if (!out) {
            perror("Output file");
        } else {
            fprintf(out, "%s", result);
            fclose(out);
        }

        free(result);
        //print timing results once the program is done
        printf("\nTotal time for %d runs: %f seconds\n", runs, totalTime);
        printf("Average time per run: %f seconds\n\n", totalTime / runs);
    }

    free(buffer);
    delete dictionary;

    MPI_Finalize();
    return 0;
}