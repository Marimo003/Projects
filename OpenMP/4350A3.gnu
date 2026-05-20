set terminal pngcairo size 1800,1000 enhanced font 'Arial,12'
set output 'Final_Assignment_Comparison.png'

set datafile separator ","

set title 'A1 (Serial) vs A2 (Threads) vs A3 (OpenMP)'
set xlabel 'Number of Runs'
set ylabel 'Time (seconds)'
set xrange [0:1.5e5]
set grid
set key left top

plot \
 'a1Data.csv' using 1:2 with lines lw 3 lc rgb 'black' title 'A1 - Serial', \
 \
 'a2Data.csv' using 1:2 with lines lw 2 lc rgb 'red'    title 'A2 - 2 threads', \
 'a2Data.csv' using 1:3 with lines lw 2 lc rgb 'orange' title 'A2 - 4 threads', \
 'a2Data.csv' using 1:4 with lines lw 2 lc rgb 'yellow' title 'A2 - 6 threads', \
 'a2Data.csv' using 1:5 with lines lw 2 lc rgb 'purple' title 'A2 - 8 threads', \
 \
 'a3Data.csv' using 1:2 with lines lw 2 lc rgb 'blue'   title 'A3 - 2 threads', \
 'a3Data.csv' using 1:3 with lines lw 2 lc rgb 'cyan'   title 'A3 - 4 threads', \
 'a3Data.csv' using 1:4 with lines lw 2 lc rgb 'green'  title 'A3 - 6 threads', \
 'a3Data.csv' using 1:5 with lines lw 2 lc rgb 'forest-green' title 'A3 - 8 threads'