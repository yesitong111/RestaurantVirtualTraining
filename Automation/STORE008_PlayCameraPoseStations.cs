using UnityEngine;

var player = GameObject.Find("Player");
if (player == null) return "NO_PLAYER";
var cam = player.GetComponentInChildren<Camera>();
player.transform.position = new Vector3(0.15f, 0.02f, -1.0f);
player.transform.rotation = Quaternion.Euler(0, 20, 0); // face stations / right BOH
if (cam != null) cam.transform.localRotation = Quaternion.Euler(5, 0, 0);
Physics.SyncTransforms();
return "POSE_STATIONS";
