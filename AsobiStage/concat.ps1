# cd <outputpath>
ffmpeg -f concat -safe 0 -i inputs.txt -c copy output.mp4
