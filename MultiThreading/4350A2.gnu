set terminal pngcairo size 1400,900 enhanced font 'Arial,12'
set output 'numRunsByThreads.png'

set datafile separator ","

set title 'Execution Time vs Number of Runs for Different Thread Counts'
set xlabel 'Number of Runs'
set ylabel 'Time (seconds)'
set grid

set key left top

plot 'numRunsByThreads.csv' using 1:2 with lines lw 3 lc rgb 'red'    title '4 threads', \
     'numRunsByThreads.csv' using 1:3 with lines lw 3 lc rgb 'blue'   title '6 threads', \
     'numRunsByThreads.csv' using 1:4 with lines lw 3 lc rgb 'green'  title '8 threads', \
     'numRunsByThreads.csv' using 1:5 with lines lw 3 lc rgb 'purple' title '10 threads',\
     'numRunsByThreads.csv' using 1:6 with lines lw 3 lc rgb 'orange' title '100 threads'