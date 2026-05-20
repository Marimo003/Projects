#include <stdio.h>
#include <stdlib.h>
#include <time.h>
#include <omp.h>

//-----------------------------------------------------------------------
//
//  prototypes
//
//  BuildMatrix:
//      Reads matrix dimensions and values from a file.
//      Allocates memory for the matrix and returns a pointer to it.
//
//  MultiplyMatrix:
//      Thread/OpenMP function that multiplies rows of matrixOne by columns of matrixTwo.
//      Stores each computed value into resultMatrix.
//      Used to perform the core matrix multiplication work in parallel.
//
//  printMatrix:
//      Prints the resulting matrix to the console.
//      Could be expanded to print to a file or format output differently
//      if additional functionality is needed.
//
//------------------------------------------------------------------------

int **BuildMatrix(FILE *fp, int *r, int *c);
void printMatrix(int **matrix, int r, int c);
//------------------------------------------------------------------------
//
//  name: assn3.c
//
//  Written by:Abdul-Wahab Imran 0757866
//
//  Purpose:
//      This C program reads two matrix files containing dimensions and values.
//      It validates user input from the command line, opens and reads the files,
//      checks whether the matrices can be multiplied, and then performs the
//      multiplication using OpenMP threads to run in parallel.
//      The program measures the time required to complete the repeated
//      multiplications, prints the resulting matrix, prints row/column totals,
//      and finally frees all dynamically allocated memory.
//
//
//  Parameters:
//      The command line should contain 3 parameters (OMP_NUM_THREADS is set externally).
//          argv[1] first matrix file
//          argv[2] second matrix file
//          argv[3] number of repetitions for benchmarking
//
//      OMP_NUM_THREADS must be set before running to control thread count.
//
//  Output:
//      The program outputs confirmation that files were processed,
//      displays the size of the resulting matrix,
//      prints the time taken to complete the repeated multiplications,
//      prints the resulting matrix,
//      prints row and column totals,
//      and confirms whether the totals match (cross-check).
//
//-------------------------------------------------------------------------------
int main(int argc, char *argv[]) {
    //correction from assignment 2 
    //Check that the user provided all required arguments
    if (argc < 4) {
        printf("\nERROR!!!!!!!!!!!!!!!!!!!!! Incorrect number of parameters\n You must provide 3 parameters in the correct order \n including OMP_NUM_THREADS=n where n is the number of thread u want \n\n Usage\n %s matrix1 matrix2 repetitions num_threads\n\n Where\n matrix1 = path to the first matrix file\n matrix2 = path to the second matrix file\n repetitions = number of times to repeat multiplication\n\n For example\n %s OMP_NUM_THREADS=4 ./Assn3 matrix_One.txt matrix_Two.txt 1000 \n\n", argv[0], argv[0]);
        return 1;
    }

    //Convert command-line arguments to integers
    int repetitions = atoi(argv[3]);

    struct timespec start, end;
    double elapsed;

    //Open the first matrix file
    FILE *fp1 = fopen(argv[1], "r");
    if (!fp1) {
        perror("Error opening first file");
        return 1;
    }

    //Open the second matrix file
    FILE *fp2 = fopen(argv[2], "r");
    if (!fp2) {
        perror("Error opening second file");
        fclose(fp1);
        return 1;
    }

    printf("\nFiles accepted: %s, %s\n", argv[1], argv[2]);

    //Read both matrices from file and point to them
    int rowOne, colOne, rowTwo, colTwo;
    int **matrixOne = BuildMatrix(fp1, &rowOne, &colOne);
    int **matrixTwo = BuildMatrix(fp2, &rowTwo, &colTwo);

    //check to see if the two matrices are multipliable (probally not a word) matrix multiplication rule
    if (colOne != rowTwo) {
        printf("\nThe matrices cannot be multiplied\n");
        return 1;
    } else {
        printf("\nThe resulting matrix will be of size %d by %d\n", rowOne, colTwo);
    }

    int n_threads = omp_get_max_threads();
    printf("\nRunning with %d OpenMP threads (set using OMP_NUM_THREADS)\n", n_threads);

    // Allocate the result matrix
    int **resultMatrix = malloc(rowOne * sizeof(int*));
    for (int i = 0; i < rowOne; i++) {
        resultMatrix[i] = calloc(colTwo, sizeof(int));
    }

    // Start timing so that graphing can be done
    clock_gettime(CLOCK_MONOTONIC, &start);

    // Repeat multiplication for benchmarking
    for (int h = 0; h < repetitions; h++) {
        //Parallelize the outer loops using OpenMP
        //collapse(2) merges i and j loops for better load balancing
        #pragma omp parallel for collapse(2)
        for (int i = 0; i < rowOne; i++) {
            for (int j = 0; j < colTwo; j++) {

                int sum = 0;

                // Standard matrix multiplication inner loop
                for (int k = 0; k < colOne; k++) {
                    sum += matrixOne[i][k] * matrixTwo[k][j];
                }

                resultMatrix[i][j] = sum;
            }
        }
    }

    // End timing
    clock_gettime(CLOCK_MONOTONIC, &end);

    // Compute elapsed time in seconds
    elapsed = (end.tv_sec - start.tv_sec) + (end.tv_nsec - start.tv_nsec) / 1e9;


    printf("\nTime elapsed with %d threads is %6f seconds\n", n_threads, elapsed);

    // Print the resulting matrix once
    printMatrix(resultMatrix, rowOne, colTwo);

    //row and column totals
    int grand_row_total = 0;
    int grand_col_total = 0;

    printf("\nRow totals \n");

    //Compute row totals in parallel
    //reduction(+:grand_row_total) ensures safe accumulation
    #pragma omp parallel for reduction(+:grand_row_total)
    for (int i = 0; i < rowOne; i++) {

        long long row_sum = 0;

        for (int j = 0; j < colTwo; j++) {
            row_sum += resultMatrix[i][j];
        }

        grand_row_total += row_sum;

        //Critical section for clean printing
        #pragma omp critical
        {
            printf("Row %d total %lld\n", i, row_sum);
        }
    }

    printf("\nColumn totals \n");

    //Compute column totals in parallel using reduction
    #pragma omp parallel for reduction(+:grand_col_total)
    for (int j = 0; j < colTwo; j++) {

        long long col_sum = 0;

        for (int i = 0; i < rowOne; i++) {
            col_sum += resultMatrix[i][j];
        }

        grand_col_total += col_sum;

        #pragma omp critical
        {
            printf("Column %d total %lld\n", j, col_sum);
        }
    }

    //Print grand totals
    printf("\nrow total   %d\n", grand_row_total);
    printf("column total %d\n", grand_col_total);

    //Cross-check totals using the accounting spreadsheet validation step
    if (grand_row_total == grand_col_total) {
        printf("Cross-check totals match \n");
    } else {
        printf("Cross-check totals DO NOT match \n");
    }

    //Free result matrix
    for (int i = 0; i < rowOne; i++) {
        free(resultMatrix[i]);
    }
    free(resultMatrix);

    //Free matrix 1
    for (int i = 0; i < rowOne; i++) {
        free(matrixOne[i]);
    }
    free(matrixOne);

    //Free matrix 2
    for (int i = 0; i < rowTwo; i++) {
        free(matrixTwo[i]);
    }
    free(matrixTwo);

    //fiinnaalllyyyy exit
    return 0;
}

//------------------------------------------------------------------
//
//  name:  BuildMatrix
//
//  Written by: Abdul-Wahab Imran 0757866
//
//  Purpose:
//      Reads matrix size and elements from the given file.
//      Dynamically allocates a 2D array based on the dimensions.
//      Fills the matrix with values from the file.
//      Returns a pointer to the allocated matrix.
//
//  Parameters:
//      FILE *fp pointer to the open matrix file
//      int *r pointer to store number of rows
//      int *c pointer to store number of columns
//      The function reads the dimensions, allocates memory,
//      loads the matrix values, and returns the completed matrix.
//
//---------------------------------------------------------------------
int **BuildMatrix(FILE *fp, int *r, int *c) {

    //Read the dimensions of the matrix
    fscanf(fp, "%d %d", r, c);

    //Allocate row pointers
    int **matrix = malloc(*r * sizeof(int*));

    //Allocate memory to each row
    for (int i = 0; i < *r; i++) {
        matrix[i] = malloc(*c * sizeof(int));
    }

    //Read values of the matrix
    for (int i = 0; i < *r; i++) {
        for (int j = 0; j < *c; j++) {
            fscanf(fp, "%d", &matrix[i][j]);
        }
    }
    
    //fclose close said file
    fclose(fp);

    //and return the resulting matrix after being built
    return matrix;
}
//--------------------------------------------------------------------
//
//  name:  printMatrix
//
//  Written by: Abdul-Wahab Imran 0757866
//
//  Purpose:
//      Prints a 2D matrix to the console.
//      Used to display the result of the matrix multiplication so the
//      user (or marker) can visually verify correctness.
//
//  Parameters:
//      int **matrix  → pointer to the 2D result matrix
//      int r         → number of rows in the matrix
//      int c         → number of columns in the matrix
//
//  Output:
//      Prints the matrix in row-major order, one row per line.
//
//------------------------------------------------------------------------
void printMatrix(int **matrix, int r, int c) {

    printf("\nResulting matrix \n");

    for (int i = 0; i < r; i++) {

        for (int j = 0; j < c; j++) {
            printf("%d ", matrix[i][j]);
        }

        printf("\n");
    }
}