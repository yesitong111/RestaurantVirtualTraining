using UnityEditor;
using UnityEngine;

return "playing=" + Application.isPlaying
       + " paused=" + EditorApplication.isPaused
       + " timeScale=" + Time.timeScale
       + " frame=" + Time.frameCount
       + " realtime=" + Time.realtimeSinceStartup.ToString("0.0");
