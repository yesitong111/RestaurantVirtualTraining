"""Encode the rendered frames with ffmpeg (system Python and imageio-ffmpeg)."""
import imageio_ffmpeg
from pathlib import Path
import subprocess

frames=[Path('frames/step%03d.png'%f) for f in range(1,111,2)]
assert all(p.is_file() for p in frames)
ffmpeg=imageio_ffmpeg.get_ffmpeg_exe()
with subprocess.Popen([ffmpeg,'-loglevel','error','-y','-f','image2pipe','-framerate','15','-vcodec','png','-i','-','-an','-c:v','libx264','-crf','16','-pix_fmt','yuv420p','-movflags','+faststart','Basket.mp4'],stdin=subprocess.PIPE) as process:
    for p in frames:
        process.stdin.write(p.read_bytes())
    process.stdin.close()
    assert process.wait()==0
subprocess.run([ffmpeg,'-v','error','-xerror','-i','Basket.mp4','-f','null','-'],check=True)
print('Encoded and decoded',len(frames),'frames')
