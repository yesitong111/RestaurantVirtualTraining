using UnityEngine;

var player = GameObject.Find("Player");
if (player == null) return "NO_PLAYER";
var cam = player.GetComponentInChildren<Camera>();
player.transform.position = new Vector3(-0.4f, 0.02f, -0.4f);
player.transform.rotation = Quaternion.Euler(0, -55, 0); // face induction island left-back
if (cam != null) cam.transform.localRotation = Quaternion.Euler(8, 0, 0);
Physics.SyncTransforms();
return "POSE_BOH";
