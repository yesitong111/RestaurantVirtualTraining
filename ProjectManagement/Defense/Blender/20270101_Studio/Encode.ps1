$ErrorActionPreference='Stop'
$ff=python -c "import imageio_ffmpeg; print(imageio_ffmpeg.get_ffmpeg_exe())"
$out='TrainingPlatform/Admin/public/demos'
[IO.Directory]::CreateDirectory("$pwd/$out")|Out-Null
foreach($id in 'Serve','Place','Order','Wipe','Sort','Clear','Wash','Stock','Basket'){
    for($i=0;$i -lt 90 -and !(Test-Path "G:/pg102/final/$id/539.jpg");$i++){Start-Sleep 2}
    & $ff -loglevel error -y -framerate 30 -i "G:/pg102/final/$id/%03d.jpg" -i "Assets/Resources/Procedure/${id}100.ogg" -c:v libx264 -threads 5 -crf 20 -pix_fmt yuv420p -c:a aac -b:a 80k -movflags +faststart -t 18 "$out/$id.mp4"
    if($LASTEXITCODE){throw $id}
    Write-Output $id
}
