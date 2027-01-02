"""Run a rendered Unity player on an isolated Windows desktop. Requires pywin32."""
from datetime import datetime
from pathlib import Path
import csv
import shutil
import subprocess
import sys
import time

import win32event
import win32process
import win32service

exe = Path(sys.argv[1]).resolve(strict=True)
stamp = datetime.now().strftime('%Y%m%d-%H%M%S')
run = Path('Temp', 'WindowsAcceptance-' + stamp).resolve()
run.mkdir(parents=True)
output = Path.home() / 'AppData/LocalLow/RestaurantVirtualTraining/米线餐饮岗位虚拟仿真培训/Acceptance'
files = ['run.txt', 'performance.csv']
for item in files:
    if (output / item).exists():
        shutil.move(output / item, run / ('old-' + item))
startup = win32process.STARTUPINFO()
startup.lpDesktop = 'TrainingTest' + stamp
desktop = win32service.CreateDesktop(startup.lpDesktop, 0, 0x1ff, None)
args = [str(exe), '-trainingAcceptance', '-screen-fullscreen', '0', '-screen-width',
        '1280', '-screen-height', '720', '-logFile', str(run / 'Player.log')]
start = time.perf_counter()
process, thread, pid, tid = win32process.CreateProcess(
    str(exe), subprocess.list2cmdline(args), None, None, False, 0, None, str(exe.parent), startup)
print(run, pid, flush=True)
while not (output / 'run.txt').exists() and time.perf_counter()-start < 30:
    time.sleep(.025)
first = time.perf_counter()-start
if win32event.WaitForSingleObject(process, 120000) != win32event.WAIT_OBJECT_0:
    raise TimeoutError('Player timeout')
code = win32process.GetExitCodeProcess(process)
for item in files:
    shutil.copy(output / item, run / item)
with (run / 'run.txt').open('a') as f:
    f.write(f'ProcessToFirstFrameSeconds {first:.4f}\nExitCode {code}\n')
summary = (run / 'run.txt').read_text()
print(summary)
rows = list(csv.DictReader((run / 'performance.csv').open()))
if code or first > 12 or len(rows) != 12 or min(float(r['mean_fps']) for r in rows) < 30 or 'Errors 0' not in summary.splitlines():
    raise RuntimeError('Acceptance failed')
print('PASS')
