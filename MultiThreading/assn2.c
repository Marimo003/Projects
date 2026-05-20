#include <pthread.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <time.h>

//max number of threads 8 but will change to 10 in testing 
#define MAX_THREADS 8

//
// Global Variables
//
//  purpose:
//
//  int **m1, **m2, **resultMatrix, int rowOne, colOne, rowTwo, colTwo, int repetitions:
//      These variables are shared across all functions and threads.
//      m1 and m2 store the two input matrices.
//      resultMatrix stores the product of m1 and m2.
//      rowOne, colOne represent dimensions of matrix 1.
//      rowTwo, colTwo represent dimensions of matrix 2.
//      repetitions determines how many times the multiplication
//      is repeated for benchmarking/timing purposes.
//

//will declare some global variables here later on especially pthreads
int **m1, **m2, **resultMatrix;
int rowOne, colOne, rowTwo, colTwo;
int repetitions;

//
// Sturct thread_args
//
//  purpose:
//      This structure is used to pass information
//      to each thread. Each thread is responsible for computing
//      rows in the resulting matrix.
//      loop_start indicates the starting row.
//      loop_end indicates the ending row.
//

//now a struct for thread arguments from lab 6
struct thread_args
{
    int loop_start;   // which is the 1st element to sum
    int loop_end;     // which is the last
};

//
//  prototypes
//
// BuildMatrix:
//     Reads matrix dimensions and values from a file allocates memory and returns the matrix.
//
// MultiplyMatrix:
//     Thread function that multiplies the rows of m1 and m2 and stores results in resultMatrix.
//
// printMatrix:
//     Prints the resulting matrix what else could it do well maybe more
//     if there needs to be more implemented in it
//

int** BuildMatrix(FILE *fp, int *r, int *c);
void* MultiplyMatrix(void *args);
void printMatrix();


//--------------------------------------------------------------------
//
//  name:  assn2.c
//
//  Written by: Abdul-Wahab Imran 0757866
//
//  Purpose:  this is a c code that will be taking two text files that
//            have matrices in them with dimensions it will validate the 
//            the user input in the cmd line open and read the two files
//            check to see if the matrices can be multiplied make threads to
//            perform the multiplication in parralel
//            measure the time it took to do the process and print the results
//            and free the allocatied memory
//
//
//  Parameters:  The comamnd line should contain 5 parameters.
//               argc is the file name well output file name
//               argv[1] is the first matrix file
//               argv[2] is the second matrix file
//               argv[3] is the number of iterations the user wants to run
//               argv[4] is the numebr of threads the user wants to use
//
//   Output: This code should oputput a success message in processing the text files
//           it should display the size of the resulting matrix the time is took to process
//           and lastly the actual matrix
//

int main(int argc, char *argv[]){

    //quite a bit of the code will be just copy paste of the code from a1
    //but ofc there will be edits to them hence you can see some functions done after main

    //code form a1
    //check to see if the user entered any 2 file names the reason i used 3 was because the first
    //parameter or name it will look at is the program file name the other 2 the the required files
    //so now the command line take in 2 arguments 2 for matrix files and 1 for the number of repetitions
    
    //a change here is that user will input ANOTHER parameter for the number of threads they want ot make
    //one more arg for 0 num threads

    if(argc < 5){

        //very much so the error message well goodbye message saying no files were provided or not the correct files
        //although i should later in the 3rd assignment consider the fact that i should add some edge cases to check the
        //whether the command line instructions were correct.

        printf("\nno files were provided...Goodbye...or try again\n");

        //return 1 to exit simple shiii
        return 1;
    }

    //number of threads the user wants and repetitions
    repetitions = atoi(argv[3]);
    int n_threads = atoi(argv[4]);

    //keeping track well printing out the time it takes depending on the time it takes per interation
    //so i will use what ever i results i get in the graph which will represent well show same thing
    //on the number of interations by time.

    //soooooo simply saying i am declaring the variable that will be used to see how long my code will run
    //based off the number of threads and ofc iterations
    struct timespec start, end;
    double elapsed;

    //now that the user has entered the two files to going to make a pointer fp1 which will point to the 
    //first file that is read in hence i use fopen here with "r" which just tells it to read
    FILE *fp1 = fopen(argv[1], "r");

    //if any error so if any type of error occurs when opening the file 
    if(!fp1){

        //since a error occured most likely me testing or incorrect user entry to here is my exciting message
        perror("\nHmmm idk y the file didnt open maybe me or you either way SKILL ISSUE\n");
        return 1;
    }

    //Now on for the second item which will be read the same way really just copy n paste from the above code
    FILE *fp2 = fopen(argv[2], "r");

    //if any error so if any type of error occurs when opening the file 
    if(!fp2){

        //since a error occured most likely me testing or incorrect user entry to here is my exciting message
        perror("\nHmmm idk y the file didnt open maybe me or you either way SKILL ISSUE\n");
        fclose(fp1);
        return 1;
    }

    //now that hopefully there were no errors the success message
    printf("\nnow here i present to u prof or marker that the files were accepted %s, %s =)\n",argv[1], argv[2]);

    //now calling buildMatrix to build the two of them
    m1 = BuildMatrix(fp1, &rowOne, &colOne);
    m2 = BuildMatrix(fp2, &rowTwo, &colTwo);

    //now to check if the 2 matrixes are able to be multiplied with
    //now checking whether the coloum of m1 and row size of m2 is the same since it is the basic
    //rule of matrix multiplication thank you organic chemistry (youtube channel)
    if(colOne != rowTwo){

        //reult for no
        printf("\nthe matrix is not one that can be multiplied\n");

        //exit - may remove
        return 1;
        
    }else{

        //otherwise success
        printf("\nthe resulting matrix will be of size %d x %d\n",rowOne, colTwo);
    }

    // thread count validation MUST happen here (after rowOne is known)
    if (n_threads < 1) {
        printf("invalid number of threads\n");
        return 1;
    }
    if (n_threads > rowOne) {
        n_threads = rowOne;
    }

    //now declaring the another 2d for the resuting matrix which will be used later
    resultMatrix = malloc(rowOne * sizeof(int*));
    for(int i = 0; i < rowOne; i++){
        resultMatrix[i] = calloc(colTwo, sizeof(int));
    }

    //now here I am some what mimicking well resusing the code from lab 6 into my a2 code here 
    pthread_t threads[n_threads];
    struct thread_args args[n_threads];

    int rows_per_thread = rowOne / n_threads;
    int extra = rowOne % n_threads;

    clock_gettime(CLOCK_MONOTONIC, &start);

    int current = 0;
    for(int t = 0; t < n_threads; t++){
        args[t].loop_start = current;
        args[t].loop_end = current + rows_per_thread + (t < extra ? 1 : 0);
        current = args[t].loop_end;

        pthread_create(&threads[t], NULL, MultiplyMatrix, &args[t]);
    }

    for(int t = 0; t < n_threads; t++){
        pthread_join(threads[t], NULL);
    }

    clock_gettime(CLOCK_MONOTONIC, &end);

    elapsed = (end.tv_sec - start.tv_sec) + (end.tv_nsec - start.tv_nsec) / 1e9;

    printf("\nTime elapsed: %.6f seconds\n", elapsed);

    printMatrix();

    // proper freeing of matrices
    for (int i = 0; i < rowOne; i++) free(resultMatrix[i]);
    free(resultMatrix);

    for (int i = 0; i < rowOne; i++) free(m1[i]);
    free(m1);

    for (int i = 0; i < rowTwo; i++) free(m2[i]);
    free(m2);

    return 0;
}
//
//  The function that will build the matrixes
//--------------------------------------------------------------------
//
//  name:  BuildMatrix
//
//  Written by: Abdul-Wahab Imran 0757866
//
//  Purpose:  Reads matrix size and elements from the file.
//            Dynamically allocates a 2D array based on the size.
//            creates the matrix with values from the file.
//            Returns a pointer to the allocated matrix.
//
//
//  Parameters:  The comamnd line should contain three parameters.
//               *fp this is a pointer to the text file containing the matrix
//               int *r a pointer to the number of rows in the matrix
//               int *c a pointer to the number of coloums in the matrix
//
//

int **BuildMatrix(FILE *fp, int *r, int *c){

    //so for now i will be referencing the indexes of the array index well really the 
    //files tha the user typed into the command line so multiply based on that that i will rebuild the 2
    //by passing it from main to here with the index

    fscanf(fp, "%d %d", r, c);

    int **matrix = malloc(*r * sizeof(int*));
    for(int i = 0; i < *r; i++){
        matrix[i] = malloc(*c * sizeof(int));
    }

    //now for loop to build the matrix
    for(int i = 0; i < *r; i++){
        for(int j = 0; j < *c; j++){
            fscanf(fp, "%d", &matrix[i][j]);
        }
    }

    //return the matrix back to the line that it was called from
    fclose(fp);
    return matrix;
}

//
//  the function that will multiply the matrices
//--------------------------------------------------------------------
//
//  name:  assn2.c
//
//  Written by: Abdul-Wahab Imran 0757866
//
//  Purpose:    Each thread multiplies a specific range of rows from m1
//              with m2 and stores the computed values in resultMatrix.
//              The multiplication is repeated based on the users desire ig
//              to allow for performance benchmarking.
//
//
//  Parameters:  This function has a parameter args which is a pointer to thread_args struct containing
//               the row range assigned to the thread.
//

void *MultiplyMatrix(void *args){
    //now for the multiplication since it has already been checked that the matrix is valid
    //hopefully the check was right now first i will multiply the like so lets say we have a matrix
    /* A = [3,1,4] and B=[4,3   
                          2,5
                          6,8] it is a valid matrix since A=1x3 and b=3x2 
    so for multiplication i will first multiply the row of a by the col of b the add
    the resul will be inserted into the resulting matrix
    
    now the tricky part imo is that what if the matrix has multiple rows then not just one
    well simple we repeat until there are no more columns in matrix b so based off of this*/

    struct thread_args *t = (struct thread_args*)args;

    for(int h = 0; h < repetitions; h++){

        for(int i = t->loop_start; i < t->loop_end; i++){

            for(int j = 0; j < colTwo; j++){

                resultMatrix[i][j] = 0;

                for(int k = 0; k < colOne; k++){

                    resultMatrix[i][j] += m1[i][k] * m2[k][j];

                }
            }
        }
    }

    return NULL;
}

//
//  the matrix that will print out the resulting matrix
//--------------------------------------------------------------------
//
//  name:  assn2.c
//
//  Written by: Abdul-Wahab Imran 0757866
//
//  Purpose:    Prints the resulting matrix after multiplication.
//              Displays how many times the multiplication was repeated.
//              Outputs the matrix in row-by-row format.
//
//
//  Parameters:  no parameters
//
//   Output: This function simply prints the resulting matrix
//

void printMatrix(){

    printf("\nhere is the resulting matrix based off of %d times multiplying the matrix\n",repetitions);

    for(int i = 0; i < rowOne; i++){

        for(int j = 0; j < colTwo; j++){

            printf("%d ", resultMatrix[i][j]);

        }

        printf("\n");
    }
}