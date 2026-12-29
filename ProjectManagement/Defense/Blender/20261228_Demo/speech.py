"""Windows, Python 3, imageio-ffmpeg. Build fixed six second narration slots."""
from pathlib import Path
import json, subprocess, wave, tempfile
from imageio_ffmpeg import get_ffmpeg_exe
root=Path(__file__).resolve().parents[4]/'Assets/Resources/Procedure'
with tempfile.TemporaryDirectory() as folder:
    script=Path(folder)/'talk.ps1'
    script.write_text("""
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Speech
$voice=[System.Speech.Synthesis.SpeechSynthesizer]::new()
$voice.SelectVoice('Microsoft Huihui Desktop')
$voice.Rate=0
foreach ($lesson in (Get-Content -LiteralPath $args[0] -Encoding UTF8 -Raw |ConvertFrom-Json).lessons) {
    $i=0
    foreach ($step in $lesson.steps) {
        $voice.SetOutputToWaveFile((Join-Path $PSScriptRoot ($lesson.id+$i+'.wav')))
        $voice.Speak($step.voice)
        $voice.SetOutputToNull()
        $i++
    }
}
$voice.Dispose()
""",encoding='utf-8-sig')
    subprocess.run(['powershell.exe','-NoProfile','-ExecutionPolicy','RemoteSigned','-File',script,root/'Lessons.json'],check=True)
    for lesson in json.loads((root/'Lessons.json').read_text(encoding='utf-8-sig'))['lessons']:
        name=lesson['id']
        songs=[]
        for i in range(3):
            path=Path(folder)/(name+str(i)+'.wav')
            with wave.open(str(path)) as wav:
                length=wav.getnframes()/wav.getframerate()
                assert length>1, name
                songs.append((path,length))
        print(name,[round(d,2) for _,d in songs])
        for rate in [50,75,100,150,200]:
            # Each segment gets its own tempo conversion and exact sample count.
            chunks=[]
            for path,d in songs:
                tempo=max(1,d/5.55)*rate/100
                # Fix boundaries after resampling. FFmpeg timestamps may not equal the
                # actual number of decoded samples after tempo conversion and padding.
                raw=subprocess.check_output([get_ffmpeg_exe(),'-v','error','-i',path,'-af',f'atempo={tempo:.6f}','-ac','1','-ar','24000','-f','s16le','-'])
                slot=24000*600//rate*2
                audio=bytes(24000*22//rate*2)+raw
                assert 0<len(raw) and len(audio)<=slot, (name,rate,d,len(audio),slot)
                chunks.append(audio.ljust(slot,b'\0'))
            subprocess.run([get_ffmpeg_exe(),'-y','-v','error','-ar','24000','-ac','1','-f','s16le','-i','-','-c:a','libvorbis','-q:a','4',root/f'{name}{rate}.ogg'],input=b''.join(chunks),check=True)
