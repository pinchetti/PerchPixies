#!/bin/bash
# Lays frames of a film side by side for looking over. Usage: ./strip.sh film.mp4 out.png every-nth-frame columns rows
ffmpeg -y -loglevel error -i "$1" -vf "select='not(mod(n,$3))',tile=$4x$5" -frames:v 1 "$2"
